using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MovieTicket.Data;
using MovieTicket.Models;
using Xunit;

namespace MovieTicket.Tests;

public sealed class AccountTests : IDisposable
{
    private const string Email = "login@test.local";
    private const string Password = "Test@12345";
    private readonly TestWebApp _app = new();

    public void Dispose() => _app.Dispose();

    private static UserManager<ApplicationUser> Users(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private async Task<HttpResponseMessage> Login(string password) =>
        await _app.ClientFor().PostAsync("/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["EmailAddress"] = Email, ["Password"] = password }));

    private async Task CreateLoginUser()
    {
        _app.ClientFor(); // khởi động ứng dụng
        using var scope = _app.Services.CreateScope();
        var result = await Users(scope).CreateAsync(
            new ApplicationUser { UserName = Email, Email = Email, FullName = "Login" }, Password);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Login_CorrectPassword_Redirects()
    {
        await CreateLoginUser();

        Assert.Equal(HttpStatusCode.Redirect, (await Login(Password)).StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveFailures_IsLockedOut()
    {
        await CreateLoginUser();
        for (var i = 0; i < 5; i++) await Login("Wrong@12345");

        // Đúng mật khẩu vẫn bị từ chối khi đang bị khóa
        Assert.Equal(HttpStatusCode.OK, (await Login(Password)).StatusCode);
    }

    [Fact]
    public async Task Register_WeakPassword_ShowsErrorAndCreatesNothing()
    {
        var response = await _app.ClientFor().PostAsync("/Account/Register", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["FullName"] = "A", ["EmailAddress"] = "weak@test.local",
                ["Password"] = "abc", ["ConfirmPassword"] = "abc"
            }));

        Assert.Contains("alert-danger", await response.Content.ReadAsStringAsync());
        using var db = _app.Db.NewContext();
        Assert.False(db.Users.Any(u => u.Email == "weak@test.local"));
    }

    [Fact]
    public async Task MyMovie_RequiresLogin()
    {
        var anonymous = await _app.ClientFor().GetAsync("/Movie/MyMovie");
        var user = await _app.ClientFor(TestDb.UserId).GetAsync("/Movie/MyMovie");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("Seed@12345", true)]
    public async Task Seed_CreatesAdminOnlyWhenPasswordConfigured(string? password, bool created)
    {
        using var app = _app.WithWebHostBuilder(b => b.UseSetting("Seed:AdminPassword", password));

        await AppDbInitializer.SeedUsersAndRolesAsync(new ApplicationBuilder(app.Services));

        using var scope = app.Services.CreateScope();
        var admin = await Users(scope).FindByEmailAsync("admin@etickets.com");
        Assert.Equal(created, admin != null);
        if (admin != null)
            Assert.True(await Users(scope).IsInRoleAsync(admin, "Admin"));
    }
}
