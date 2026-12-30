using System.Text;
using System.Text.Json;

namespace NoBytes.Tests.Controllers;

[TestFixture]
internal class KlantControllerTests
{
    private Mock<ILogger<ReservationController>> _loggerMock = null!;
    private Mock<UserManager<CustomUser>> _userManagerMock = null!;
    private Mock<SignInManager<CustomUser>> _signInManagerMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private TestSession _session = null!;
    private KlantController _controller = null!;

    [SetUp]
    public void Setup()
    {
        _loggerMock = new Mock<ILogger<ReservationController>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();

        var storeMock = new Mock<IUserStore<CustomUser>>();
        _userManagerMock = new Mock<UserManager<CustomUser>>(
            storeMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var contextAccessorMock = new Mock<IHttpContextAccessor>();
        var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<CustomUser>>();
        _signInManagerMock = new Mock<SignInManager<CustomUser>>(
            _userManagerMock.Object,
            contextAccessorMock.Object,
            claimsFactoryMock.Object,
            null!, null!, null!, null!);

        _controller = new KlantController(
            _loggerMock.Object,
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _unitOfWorkMock.Object,
            _mapperMock.Object);

        _session = new TestSession();
        var httpContext = new DefaultHttpContext { Session = _session };
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
    }

    [TearDown]
    public void TearDown()
    {
        _controller?.Dispose();
    }

    [Test]
    public void AddToCart_NewProduct_AddsIdToSessionAndRedirectsToBestelling()
    {
        var result = _controller.AddToCart(42);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(KlantController.Bestelling)));

        var cart = ReadCartFromSession();
        Assert.That(cart, Is.EqualTo(new[] { 42 }));
    }

    [Test]
    public void AddToCart_DuplicateProduct_DoesNotDuplicateId()
    {
        WriteCartToSession([42]);

        _controller.AddToCart(42);

        var cart = ReadCartFromSession();
        Assert.That(cart, Is.EqualTo(new[] { 42 }));
    }

    [Test]
    public void RemoveFromCart_ExistingProduct_RemovesIdAndRedirectsToBestelling()
    {
        WriteCartToSession([10, 42, 99]);

        var result = _controller.RemoveFromCart(42);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(KlantController.Bestelling)));

        var cart = ReadCartFromSession();
        Assert.That(cart, Is.EqualTo(new[] { 10, 99 }));
    }

    [Test]
    public async Task Cart_EmptySession_ReturnsEmptyListWithoutCallingRepository()
    {
        var result = await _controller.Cart();

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);
        Assert.That(viewResult!.Model, Is.InstanceOf<List<Product>>());
        Assert.That((List<Product>)viewResult.Model!, Is.Empty);
        _unitOfWorkMock.Verify(u => u.ProductRepository.GetActiveAsync(), Times.Never);
    }

    private List<int> ReadCartFromSession()
    {
        var json = _session.GetString("CART");
        return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<int>>(json) ?? [];
    }

    private void WriteCartToSession(List<int> ids)
    {
        _session.SetString("CART", JsonSerializer.Serialize(ids));
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => "test-session";
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;

        public bool TryGetValue(string key, out byte[] value)
            => _store.TryGetValue(key, out value!);
    }
}
