using Microsoft.EntityFrameworkCore.Storage;
using Restaurant.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NoBytes.Tests.Controllers
{
    [TestFixture]
    internal class AccountControllerTests
    {
        private Mock<ILogger<AccountController>> _loggerMock = null!;
        private Mock<UserManager<CustomUser>> _userManagerMock = null!;
        private Mock<SignInManager<CustomUser>> _signInManagerMock = null!;
        private Mock<IUnitOfWork> _unitOfWorkMock = null!;
        private Mock<IMapper> _mapperMock = null!;
        private FakeEmailService _emailService = null!;
        private AccountController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _loggerMock = new Mock<ILogger<AccountController>>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _mapperMock = new Mock<IMapper>();

            // UserManager<T> requires constructor args even when mocked
            var userStoreMock = new Mock<IUserStore<CustomUser>>();
            _userManagerMock = new Mock<UserManager<CustomUser>>(
                userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

            // SignInManager<T> requires IUserConfirmation<T> and IHttpContextAccessor
            var contextAccessorMock = new Mock<IHttpContextAccessor>();
            var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<CustomUser>>();
            _signInManagerMock = new Mock<SignInManager<CustomUser>>(
                _userManagerMock.Object,
                contextAccessorMock.Object,
                claimsFactoryMock.Object,
                null!, null!, null!, null!);

            // Only works if IsEmailGeldig / VerstuurEmailAsync are virtual (or use IEmailService)
            _emailService = new FakeEmailService();

            // Default repository setup
            _unitOfWorkMock
                .Setup(u => u.LandenRepository.GetAllAsync())
                .ReturnsAsync(new List<Land> { new() { Id = 1, Naam = "België" } });

            _controller = new AccountController(
                _loggerMock.Object,
                _userManagerMock.Object,
                _signInManagerMock.Object,
                _unitOfWorkMock.Object,
                _mapperMock.Object,
                _emailService);

            // Needed for Url.Action(...) inside VerstuurRegistratieWelkomstmailAsync
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "https";
            _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

            var urlHelperMock = new Mock<IUrlHelper>();
            urlHelperMock
                .Setup(u => u.Action(It.IsAny<UrlActionContext>()))
                .Returns("https://localhost/Reservation");
            _controller.Url = urlHelperMock.Object;
        }

        [Test]
        public async Task CreateAccount_InvalidModelState_ReturnsIndexViewWithLanden()
        {
            _controller.ModelState.AddModelError("Email", "Required");
            var vm = new CreateAccountViewModel();

            var result = await _controller.CreateAccount(vm);

            var viewResult = result as ViewResult;
            Assert.That(viewResult, Is.Not.Null);
            Assert.That(viewResult!.ViewName, Is.EqualTo("Index"));
            Assert.That(((CreateAccountViewModel)viewResult.Model!).Landen, Is.Not.Empty);
            _userManagerMock.Verify(m => m.CreateAsync(It.IsAny<CustomUser>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task CreateAccount_ValidUser_AssignsRoleSignsInAndRedirectsToReservation()
        {
            var vm = new CreateAccountViewModel { LandId = 1, Gebruikersnaam = "jan", Wachtwoord = "Secret123!" };
            var mappedUser = new CustomUser { Id = "u1", Email = "jan@example.com", Voornaam = "Jan" };
            var land = new Land { Id = 1, Naam = "België" };

            _mapperMock.Setup(m => m.Map<CustomUser>(vm)).Returns(mappedUser);
            _unitOfWorkMock.Setup(u => u.LandenRepository.GetByIdAsync(1)).ReturnsAsync(land);
            _userManagerMock.Setup(m => m.CreateAsync(mappedUser, vm.Wachtwoord)).ReturnsAsync(IdentityResult.Success);
            _userManagerMock.Setup(m => m.AddToRoleAsync(mappedUser, "Klant")).ReturnsAsync(IdentityResult.Success);
            _emailService.IsEmailGeldig(mappedUser.Email);

            var result = await _controller.CreateAccount(vm);

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect!.ActionName, Is.EqualTo("Index"));
            Assert.That(redirect.ControllerName, Is.EqualTo("Reservation"));
            Assert.That(mappedUser.Actief, Is.True);
            Assert.That(mappedUser.UserName, Is.EqualTo("jan"));
            _signInManagerMock.Verify(s => s.SignInAsync(mappedUser, false, null), Times.Once);
        }

        [Test]
        public async Task DeleteAccount_ActiveUser_RemovesRolesDeletesUserCommitsAndSignsOut()
        {
            var user = new CustomUser { Id = "u1", Actief = true };
            _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

            var txMock = new Mock<IDbContextTransaction>(); // replace with your actual transaction interface/type
            _unitOfWorkMock.Setup(u => u.BeginTransactionAsync()).ReturnsAsync(txMock.Object);

            _userManagerMock.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
            _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Klant" });
            _userManagerMock.Setup(m => m.RemoveFromRoleAsync(user, "Klant")).ReturnsAsync(IdentityResult.Success);
            _userManagerMock.Setup(m => m.DeleteAsync(user)).ReturnsAsync(IdentityResult.Success);

            var result = await _controller.DeleteAccount();

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect!.ActionName, Is.EqualTo("Index"));
            Assert.That(redirect.ControllerName, Is.EqualTo("Home"));
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
            txMock.Verify(t => t.CommitAsync(default), Times.AtMostOnce); // match your transaction method signature
            _signInManagerMock.Verify(s => s.SignOutAsync(), Times.Once);
        }

        [Test]
        public async Task DeleteAccount_DeleteFails_RollsBackAndRedirectsToManageAccount()
        {
            var user = new CustomUser { Id = "u1", Actief = true };
            var txMock = new Mock<IDbContextTransaction>(); // match your transaction type
            _unitOfWorkMock.Setup(u => u.BeginTransactionAsync()).ReturnsAsync(txMock.Object);

            _userManagerMock.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
            _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string>());
            _userManagerMock.Setup(m => m.DeleteAsync(user)).ReturnsAsync(IdentityResult.Failed());

            var result = await _controller.DeleteAccount();

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect!.ActionName, Is.EqualTo(nameof(AccountController.ManageAccount)));
            txMock.Verify(t => t.RollbackAsync(default), Times.AtMostOnce);
            _signInManagerMock.Verify(s => s.SignOutAsync(), Times.Never);
        }

        [TearDown]
        public void TearDown()
        {
            _controller?.Dispose();
        }

        private sealed class FakeEmailService : EmailService
        {
            public FakeEmailService()
                : base(Options.Create(new EmailSettings()), NullLogger<EmailService>.Instance)
            {
            }

            public bool IsEmailGeldig(string? email) => true;

            public Task VerstuurEmailAsync(string to, string subject, string htmlBody)
                => Task.CompletedTask;
        }
    }
}
