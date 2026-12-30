using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Restaurant.Controllers;
using Restaurant.Models;
using Restaurant.Services;
using Restaurant.ViewModels;

namespace NoBytes.Tests.Controllers;

[TestFixture]
internal class EmailsControllerTests
{
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private Mock<UserManager<CustomUser>> _userManagerMock = null!;
    private Mock<IEmailService> _emailServiceMock = null!;
    private Mock<ILogger<EmailsController>> _loggerMock = null!;
    private EmailsController _controller = null!;

    private const string OwnerId = "owner-1";

    [SetUp]
    public void Setup()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _loggerMock = new Mock<ILogger<EmailsController>>();
        _emailServiceMock = new Mock<IEmailService>();

        _emailServiceMock.Setup(e => e.IsEmailGeldig(It.IsAny<string?>())).Returns(true);
        _emailServiceMock
            .Setup(e => e.VerstuurEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var storeMock = new Mock<IUserStore<CustomUser>>();
        _userManagerMock = new Mock<UserManager<CustomUser>>(
            storeMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _userManagerMock.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns(OwnerId);
        _userManagerMock.Setup(m => m.GetUsersInRoleAsync("Klant")).ReturnsAsync(new List<CustomUser>());

        _unitOfWorkMock.Setup(u => u.MailRepository.GetAllAsync()).ReturnsAsync(new List<Mail>());
        _unitOfWorkMock
            .Setup(u => u.EmailCampaignRepository.Find(It.IsAny<Expression<Func<EmailCampaign, bool>>>()))
            .ReturnsAsync(new List<EmailCampaign>());

        _controller = new EmailsController(
            _unitOfWorkMock.Object,
            _userManagerMock.Object,
            _emailServiceMock.Object,
            _loggerMock.Object);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, OwnerId), new Claim(ClaimTypes.Role, "Eigenaar")],
                "TestAuth"))
        };
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }

    [TearDown]
    public void TearDown()
    {
        _controller?.Dispose();
    }

    [Test]
    public async Task Edit_Post_InvalidCommand_ReturnsBadRequest()
    {
        var result = await _controller.Edit(new EmailEditorViewModel(), "publish");

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task Edit_Post_DraftValid_AddsCampaignSavesAndRedirectsToEdit()
    {
        EmailCampaign? added = null;
        _unitOfWorkMock
            .Setup(u => u.EmailCampaignRepository.AddAsync(It.IsAny<EmailCampaign>()))
            .Callback<EmailCampaign>(c =>
            {
                c.Id = Guid.NewGuid();
                added = c;
            })
            .Returns(Task.CompletedTask);

        var vm = new EmailEditorViewModel
        {
            Naam = "Nieuwsbrief",
            Onderwerp = "Welkom",
            Body = "Tekst"
        };

        var result = await _controller.Edit(vm, "draft");

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(EmailsController.Edit)));
        Assert.That(added, Is.Not.Null);
        Assert.That(added!.OwnerId, Is.EqualTo(OwnerId));
        Assert.That(added.Status, Is.EqualTo("Concept"));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task Edit_Post_TemplateCommand_CommitsTransactionAndSetsTempData()
    {
        var txMock = CreateTransactionMock();
        _unitOfWorkMock.Setup(u => u.BeginTransactionAsync()).ReturnsAsync(txMock.Object);
        _unitOfWorkMock
            .Setup(u => u.EmailCampaignRepository.AddAsync(It.IsAny<EmailCampaign>()))
            .Callback<EmailCampaign>(c => c.Id = Guid.NewGuid())
            .Returns(Task.CompletedTask);

        var vm = new EmailEditorViewModel
        {
            Naam = "Seizoensmail",
            Onderwerp = "Nieuw menu",
            Body = "<p>Welkom</p>"
        };

        var result = await _controller.Edit(vm, "template");

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        Assert.That(_controller.TempData["SuccessMessage"], Is.EqualTo("Template opgeslagen voor hergebruik."));
        txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Send_Unconfirmed_RedirectsToPreviewWithError()
    {
        var id = Guid.NewGuid();
        var version = Guid.NewGuid();
        var campaign = new EmailCampaign
        {
            Id = id,
            OwnerId = OwnerId,
            Status = "Preview",
            Version = version
        };
        _unitOfWorkMock.Setup(u => u.EmailCampaignRepository.GetByIdAsync(id)).ReturnsAsync(campaign);

        var result = await _controller.Send(id, version, confirmed: false);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(EmailsController.Preview)));
        Assert.That(_controller.TempData["ErrorMessage"], Is.Not.Null);
        _unitOfWorkMock.Verify(u => u.BeginTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task Send_VersionMismatch_ReturnsConflict()
    {
        var id = Guid.NewGuid();
        var campaign = new EmailCampaign
        {
            Id = id,
            OwnerId = OwnerId,
            Status = "Preview",
            Version = Guid.NewGuid()
        };
        _unitOfWorkMock.Setup(u => u.EmailCampaignRepository.GetByIdAsync(id)).ReturnsAsync(campaign);

        var result = await _controller.Send(id, Guid.NewGuid(), confirmed: true);

        Assert.That(result, Is.InstanceOf<ConflictObjectResult>());
    }

    [Test]
    public async Task Send_ValidCampaign_ClaimsTransactionSendsEmailAndRedirectsToReport()
    {
        var id = Guid.NewGuid();
        var version = Guid.NewGuid();
        var customer = new CustomUser
        {
            Id = "cust-1",
            Actief = true,
            Email = "klant@example.com",
            Voornaam = "Sofie",
            Achternaam = "Peeters"
        };
        var recipients = new List<EmailRecipient>
        {
            new("cust-1", "Sofie Peeters", "klant@example.com", "Sofie", "Peeters")
        };
        var campaign = new EmailCampaign
        {
            Id = id,
            OwnerId = OwnerId,
            Status = "Preview",
            Version = version,
            Naam = "Actie",
            Onderwerp = "Hallo {VOORNAAM}",
            Body = "<p>Welkom</p>",
            OntvangersJson = JsonSerializer.Serialize(new[] { "cust-1" }),
            RapportJson = JsonSerializer.Serialize(recipients)
        };

        _userManagerMock.Setup(m => m.GetUsersInRoleAsync("Klant")).ReturnsAsync(new List<CustomUser> { customer });
        _unitOfWorkMock.Setup(u => u.EmailCampaignRepository.GetByIdAsync(id)).ReturnsAsync(campaign);

        var txMock = CreateTransactionMock();
        _unitOfWorkMock.Setup(u => u.BeginTransactionAsync()).ReturnsAsync(txMock.Object);

        var result = await _controller.Send(id, version, confirmed: true);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(EmailsController.Report)));
        Assert.That(campaign.Status, Is.EqualTo("Voltooid"));
        _emailServiceMock.Verify(
            e => e.VerstuurEmailAsync("klant@example.com", "Hallo Sofie", It.IsAny<string>()),
            Times.Once);
        txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Send_EmailServiceUnavailable_MarksCampaignFailedAndRedirectsToReport()
    {
        var id = Guid.NewGuid();
        var version = Guid.NewGuid();
        var customer = new CustomUser
        {
            Id = "cust-1",
            Actief = true,
            Email = "klant@example.com",
            Voornaam = "Sofie",
            Achternaam = "Peeters"
        };
        var recipients = new List<EmailRecipient>
        {
            new("cust-1", "Sofie Peeters", "klant@example.com", "Sofie", "Peeters")
        };
        var campaign = new EmailCampaign
        {
            Id = id,
            OwnerId = OwnerId,
            Status = "Preview",
            Version = version,
            Naam = "Actie",
            Onderwerp = "Hallo {VOORNAAM}",
            Body = "<p>Welkom</p>",
            OntvangersJson = JsonSerializer.Serialize(new[] { "cust-1" }),
            RapportJson = JsonSerializer.Serialize(recipients)
        };

        _userManagerMock.Setup(m => m.GetUsersInRoleAsync("Klant")).ReturnsAsync(new List<CustomUser> { customer });
        _unitOfWorkMock.Setup(u => u.EmailCampaignRepository.GetByIdAsync(id)).ReturnsAsync(campaign);
        _emailServiceMock
            .Setup(e => e.VerstuurEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new EmailServiceUnavailableException(new InvalidOperationException("SMTP down")));

        var txMock = CreateTransactionMock();
        _unitOfWorkMock.Setup(u => u.BeginTransactionAsync()).ReturnsAsync(txMock.Object);

        var result = await _controller.Send(id, version, confirmed: true);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(EmailsController.Report)));
        Assert.That(campaign.Status, Is.EqualTo("Mislukt"));
    }

    private static Mock<IDbContextTransaction> CreateTransactionMock()
    {
        var txMock = new Mock<IDbContextTransaction>();
        txMock.As<IAsyncDisposable>()
            .Setup(d => d.DisposeAsync())
            .Returns(ValueTask.CompletedTask);
        return txMock;
    }
}