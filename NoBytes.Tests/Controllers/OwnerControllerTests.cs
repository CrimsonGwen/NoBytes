using Microsoft.AspNetCore.Mvc.Rendering;
using Restaurant.ViewModels;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace NoBytes.Tests.Controllers;

[TestFixture]
internal class OwnerControllerTests
{
    private Mock<ILogger<OwnerController>> _loggerMock = null!;
    private Mock<UserManager<CustomUser>> _userManagerMock = null!;
    private Mock<RoleManager<IdentityRole>> _roleManagerMock = null!;
    private Mock<SignInManager<CustomUser>> _signInManagerMock = null!;
    private Mock<IUnitOfWork> _contextMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private Mock<ILookupNormalizer> _keyNormalizerMock = null!;
    private OwnerController _controller = null!;

    [SetUp]
    public void Setup()
    {
        _loggerMock = new Mock<ILogger<OwnerController>>();
        _contextMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();
        _keyNormalizerMock = new Mock<ILookupNormalizer>();

        var userStoreMock = new Mock<IUserStore<CustomUser>>();
        _userManagerMock = new Mock<UserManager<CustomUser>>(
            userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var roleStoreMock = new Mock<IRoleStore<IdentityRole>>();
        _roleManagerMock = new Mock<RoleManager<IdentityRole>>(
            roleStoreMock.Object, null!, null!, null!, null!);

        var roles = new List<IdentityRole>
        {
            new("Eigenaar"),
            new("Ober"),
            new("Klant")
        }.AsQueryable();

        _roleManagerMock
            .Setup(r => r.Roles)
            .Returns(new TestAsyncEnumerable<IdentityRole>(roles));

        var contextAccessorMock = new Mock<IHttpContextAccessor>();
        var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<CustomUser>>();
        _signInManagerMock = new Mock<SignInManager<CustomUser>>(
            _userManagerMock.Object,
            contextAccessorMock.Object,
            claimsFactoryMock.Object,
            null!, null!, null!, null!);

        _contextMock.Setup(c => c.LandenRepository.GetAllAsync())
            .ReturnsAsync(new List<Land> { new() { Id = 1, Naam = "België" } });

        _controller = new OwnerController(
            _loggerMock.Object,
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _contextMock.Object,
            _mapperMock.Object,
            _keyNormalizerMock.Object,
            _roleManagerMock.Object);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

        var urlHelperMock = new Mock<IUrlHelper>();
        urlHelperMock.Setup(u => u.Action(It.IsAny<UrlActionContext>()))
            .Returns("https://localhost/Account/ResetPassword");
        _controller.Url = urlHelperMock.Object;

    }

    [TearDown]
    public void TearDown()
    {
        _controller?.Dispose();
    }

    [Test]
    public async Task CreateUser_MissingPassword_ReturnsUserFormViewWithModelError()
    {
        var vm = new OwnerUserFormViewModel
        {
            Email = "nieuw@example.com",
            Voornaam = "Jan",
            Achternaam = "Peeters",
            Rol = "Ober",
            LandId = 1,
            TijdelijkWachtwoord = ""
        };

        _contextMock.Setup(c => c.LandenRepository.GetByIdAsync(1))
            .ReturnsAsync(new Land { Id = 1, Naam = "België" });

        var result = await _controller.CreateUser(vm);

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);
        Assert.That(viewResult!.ViewName, Is.EqualTo("UserForm"));
        Assert.That(_controller.ModelState.ContainsKey(nameof(vm.TijdelijkWachtwoord)), Is.True);
        _userManagerMock.Verify(m => m.CreateAsync(It.IsAny<CustomUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task CreateUser_ValidInput_CreatesUserAssignsRoleAndRedirectsToUsers()
    {
        var vm = new OwnerUserFormViewModel
        {
            Voornaam = "Jan",
            Achternaam = "Peeters",
            Email = "jan@example.com",
            UserName = "janp",
            Rol = "Ober",
            Actief = true,
            LandId = 1,
            TijdelijkWachtwoord = "TempPassword123!"
        };

        _contextMock.Setup(c => c.LandenRepository.GetByIdAsync(1))
            .ReturnsAsync(new Land { Id = 1, Naam = "België" });
        _userManagerMock.Setup(m => m.FindByEmailAsync("jan@example.com")).ReturnsAsync((CustomUser?)null);
        _userManagerMock.Setup(m => m.FindByNameAsync("janp")).ReturnsAsync((CustomUser?)null);
        _userManagerMock.Setup(m => m.CreateAsync(It.IsAny<CustomUser>(), vm.TijdelijkWachtwoord))
            .ReturnsAsync(IdentityResult.Success);
        _roleManagerMock.Setup(r => r.RoleExistsAsync("Ober")).ReturnsAsync(true);
        _userManagerMock.Setup(m => m.AddToRoleAsync(It.IsAny<CustomUser>(), "Ober"))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.GeneratePasswordResetTokenAsync(It.IsAny<CustomUser>()))
            .ReturnsAsync("token");

        var result = await _controller.CreateUser(vm);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(OwnerController.Users)));
        _userManagerMock.Verify(m => m.AddToRoleAsync(It.IsAny<CustomUser>(), "Ober"), Times.Once);
    }

    [Test]
    public async Task EditReservatie_IdMismatch_ReturnsBadRequest()
    {
        var model = new EditReservationViewModel { Id = 2 };

        var result = await _controller.EditReservatie(1, model);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task EditReservatie_SlotUnavailable_ReturnsViewWithAlternativesAndModelError()
    {
        var reservatie = new Reservatie
        {
            Id = 10,
            KlantId = "u1",
            Datum = DateTime.Today.AddDays(2),
            TijdSlotId = 1,
            AantalPersonen = 4,
            Tafellijsten = []
        };

        _contextMock.Setup(c => c.ReservatieRepository.Find(
                It.IsAny<Expression<Func<Reservatie, bool>>>(),
                It.IsAny<Expression<Func<Reservatie, object>>[]>()))
            .ReturnsAsync(new List<Reservatie> { reservatie });

        _contextMock.Setup(c => c.CustomTafelRepository.GetTijdSlotSelectListAsync())
            .ReturnsAsync(new List<SelectListItem>());
        _contextMock.Setup(c => c.CustomTafelRepository.CheckAvailabilityAsync(
                DateTime.Today.AddDays(3), 2, 4, 10))
            .ReturnsAsync(false);
        _contextMock.Setup(c => c.CustomTafelRepository.GetAlternativeSlotsAsync(
                DateTime.Today.AddDays(3), 4, 10))
            .ReturnsAsync(new List<string>());

        var model = new EditReservationViewModel
        {
            Id = 10,
            Datum = DateTime.Today.AddDays(3),
            TijdSlotId = 2,
            AantalPersonen = 4
        };

        var result = await _controller.EditReservatie(10, model);

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);
        Assert.That(_controller.ModelState.ContainsKey(nameof(model.TijdSlotId)), Is.True);
        _contextMock.Verify(c => c.SaveChangesAsync(), Times.Never);
    }

    private sealed class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
    {
        public TestAsyncEnumerable(IEnumerable<T> enumerable) : base(enumerable) { }
        public TestAsyncEnumerable(Expression expression) : base(expression) { }

        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new TestAsyncEnumerator(this.AsEnumerable().GetEnumerator());

        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);

        private sealed class TestAsyncEnumerator : IAsyncEnumerator<T>
        {
            private readonly IEnumerator<T> _inner;
            public TestAsyncEnumerator(IEnumerator<T> inner) => _inner = inner;
            public T Current => _inner.Current;
            public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(_inner.MoveNext());
            public ValueTask DisposeAsync() { _inner.Dispose(); return ValueTask.CompletedTask; }
        }
    }

    private sealed class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
    {
        private readonly IQueryProvider _inner;
        public TestAsyncQueryProvider(IQueryProvider inner) => _inner = inner;

        public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<TEntity>(expression);
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
            => new TestAsyncEnumerable<TElement>(expression);

        public object Execute(Expression expression) => _inner.Execute(expression)!;
        public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression)!;

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments()[0];
            var executeMethod = typeof(IQueryProvider)
                .GetMethod(nameof(IQueryProvider.Execute), 1, [typeof(Expression)])!
                .MakeGenericMethod(resultType);
            var executionResult = executeMethod.Invoke(_inner, [expression]);

            return (TResult)typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(resultType)
                .Invoke(null, [executionResult])!;
        }
    }
}