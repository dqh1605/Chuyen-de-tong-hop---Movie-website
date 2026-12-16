using System.Net;
using MovieTicket.Data.Enums;
using MovieTicket.Models;
using Xunit;

namespace MovieTicket.Tests;

public sealed class AccessControlTests : IDisposable
{
    private readonly TestWebApp _app = new();

    public AccessControlTests()
    {
        // StreamVideo đọc file trong thư mục đang chạy; tạo video giả nếu chưa có
        var folder = Path.Combine(Directory.GetCurrentDirectory(), "VideosStorage");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "1.mp4");
        if (!File.Exists(file)) File.WriteAllBytes(file, new byte[] { 0, 1, 2, 3 });
    }

    public void Dispose() => _app.Dispose();

    private int AddMovie(MovieAccessType access, int endInDays = 10)
    {
        using var db = _app.Db.NewContext();
        var movie = new Movie
        {
            Name = "m", Description = "d", ImageURL = "u", Price = 50000, AccessType = access,
            StartDate = DateTime.Now.AddDays(-20), EndDate = DateTime.Now.AddDays(endInDays),
            Producer = new Producer { FullName = "P", Bio = "B", ProfilePictureURL = "u" }
        };
        db.Movies.Add(movie);
        db.SaveChanges();
        return movie.Id;
    }

    private void Buy(int movieId, string userId)
    {
        using var db = _app.Db.NewContext();
        db.Orders.Add(new Orders
        {
            UserId = userId, Email = "a@test.local", OrderTime = DateTime.Now,
            OrderItems = new List<OrderItem> { new() { MovieId = movieId, Price = 50000 } }
        });
        db.SaveChanges();
    }

    private void Subscribe(int startInDays, int endInDays) =>
        _app.Db.AddSubscription(_app.Db.AddPlan().Id, SubscriptionStatus.Active,
            DateTime.Now.AddDays(startInDays), DateTime.Now.AddDays(endInDays));

    private async Task<HttpStatusCode> Watch(int movieId, string? userId = TestDb.UserId, string role = "User")
    {
        using var response = await _app.ClientFor(userId, role).GetAsync($"/Movie/StreamVideo/{movieId}");
        return response.StatusCode;
    }

    [Theory]
    [InlineData("/Actor")]
    [InlineData("/Producer")]
    [InlineData("/SubscriptionPlan")]
    public async Task AdminPages_OnlyForAdmin(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _app.ClientFor().GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _app.ClientFor(TestDb.UserId).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _app.ClientFor(TestDb.UserId, "Admin").GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/Movie/Create")]
    [InlineData("/Dashboard")]
    [InlineData("/Account/Users")]
    public async Task OtherAdminPages_RejectNormalUser(string url)
    {
        var response = await _app.ClientFor(TestDb.UserId).GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/Orders")]
    [InlineData("/Orders/ShoppingCart")]
    [InlineData("/Subscription/My")]
    public async Task UserPages_RequireLogin(string url)
    {
        var response = await _app.ClientFor().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminPost_NormalUser_IsForbiddenAndChangesNothing()
    {
        var plan = _app.Db.AddPlan();

        var response = await _app.ClientFor(TestDb.UserId)
            .PostAsync($"/SubscriptionPlan/Deactivate/{plan.Id}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var db = _app.Db.NewContext();
        Assert.True(db.SubscriptionPlans.Single(p => p.Id == plan.Id).IsActive);
    }

    [Fact]
    public async Task Video_Anonymous_IsUnauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await Watch(AddMovie(MovieAccessType.Both), userId: null));

    [Fact]
    public async Task Video_NotBoughtNoSubscription_IsForbidden() =>
        Assert.Equal(HttpStatusCode.Forbidden, await Watch(AddMovie(MovieAccessType.Both)));

    [Fact]
    public async Task Video_Admin_IsAllowed() =>
        Assert.Equal(HttpStatusCode.OK, await Watch(AddMovie(MovieAccessType.PayPerView), role: "Admin"));

    [Fact]
    public async Task Video_Purchase_OnlyAllowsTheBuyer()
    {
        var id = AddMovie(MovieAccessType.PayPerView);
        Buy(id, TestDb.UserId);

        Assert.Equal(HttpStatusCode.OK, await Watch(id));
        Assert.Equal(HttpStatusCode.Forbidden, await Watch(id, TestDb.OtherUserId));
    }

    [Theory]
    [InlineData(MovieAccessType.Subscription, -5, 25, 10, HttpStatusCode.OK)]
    [InlineData(MovieAccessType.Both, -5, 25, 10, HttpStatusCode.OK)]
    [InlineData(MovieAccessType.PayPerView, -5, 25, 10, HttpStatusCode.Forbidden)] // phim không thuộc gói
    [InlineData(MovieAccessType.Subscription, -40, -10, 10, HttpStatusCode.Forbidden)] // gói hết hạn
    [InlineData(MovieAccessType.Subscription, 5, 35, 10, HttpStatusCode.Forbidden)] // gói chưa bắt đầu
    [InlineData(MovieAccessType.Subscription, -5, 25, -1, HttpStatusCode.Forbidden)] // phim đã kết thúc
    public async Task Video_Subscription(MovieAccessType access, int subStart, int subEnd,
        int movieEnd, HttpStatusCode expected)
    {
        var id = AddMovie(access, movieEnd);
        Subscribe(subStart, subEnd);

        Assert.Equal(expected, await Watch(id));
    }
}
