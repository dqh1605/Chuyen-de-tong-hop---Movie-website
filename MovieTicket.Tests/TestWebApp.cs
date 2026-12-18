using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MovieTicket.Data;

namespace MovieTicket.Tests;

// Chạy ứng dụng thật trong bộ nhớ, thay SQL Server bằng SQLite và cookie bằng đăng nhập giả lập
public sealed class TestWebApp : WebApplicationFactory<Program>
{
    public TestDb Db { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs bỏ qua migrate và seed ở môi trường này
        builder.UseEnvironment("Testing");
        // Khóa giả để test tự ký được kết quả VnPay
        builder.UseSetting("Vnpay:TmnCode", "TESTCODE");
        builder.UseSetting("Vnpay:HashSecret", TestVnPay.Secret);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDBContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDBContext>>();
            services.AddDbContext<AppDBContext>(o => o.UseSqlite(Db.Connection));

            services.AddAuthentication(o =>
                {
                    o.DefaultAuthenticateScheme = TestAuthHandler.Name;
                    o.DefaultChallengeScheme = TestAuthHandler.Name;
                    o.DefaultForbidScheme = TestAuthHandler.Name;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Name, _ => { });
        });
    }

    // userId = null nghĩa là khách chưa đăng nhập
    public HttpClient ClientFor(string? userId = null, string role = "User")
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        if (userId != null)
        {
            client.DefaultRequestHeaders.Add("X-Test-User", userId);
            client.DefaultRequestHeaders.Add("X-Test-Role", role);
        }
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) Db.Dispose();
    }
}

public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Name = "Test";

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? userId = Request.Headers["X-Test-User"];
        if (string.IsNullOrEmpty(userId))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userId),
            new Claim(ClaimTypes.Role, Request.Headers["X-Test-Role"].ToString())
        }, Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
