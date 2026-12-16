using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MovieTicket.Data;
using MovieTicket.Data.Enums;
using MovieTicket.Models;

namespace MovieTicket.Tests;

// Mỗi test dùng một database SQLite riêng trong bộ nhớ
public sealed class TestDb : IDisposable
{
    public const string UserId = "user-1";
    public const string OtherUserId = "user-2";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDb()
    {
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
        foreach (var id in new[] { UserId, OtherUserId })
            db.Users.Add(new ApplicationUser { Id = id, UserName = id, Email = id + "@test.local", FullName = id });
        db.SaveChanges();
    }

    public SqliteConnection Connection => _connection;

    // Context mới để kiểm tra dữ liệu thật trong database, không lấy từ bộ nhớ đệm của EF
    public AppDBContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDBContext>().UseSqlite(_connection).Options);

    public SubscriptionPlan AddPlan(int days = 30, int price = 50000, bool active = true)
    {
        using var db = NewContext();
        var plan = new SubscriptionPlan { Name = $"Plan {days}", DurationDays = days, Price = price, IsActive = active };
        db.SubscriptionPlans.Add(plan);
        db.SaveChanges();
        return plan;
    }

    public int AddSubscription(int planId, SubscriptionStatus status = SubscriptionStatus.Pending,
        DateTime? start = null, DateTime? end = null, string userId = UserId)
    {
        using var db = NewContext();
        var sub = new UserSubscription
        {
            UserId = userId, PlanId = planId, Status = status, StartDate = start, EndDate = end
        };
        db.UserSubscriptions.Add(sub);
        db.SaveChanges();
        return sub.Id;
    }

    public UserSubscription Subscription(int id)
    {
        using var db = NewContext();
        return db.UserSubscriptions.AsNoTracking().Single(s => s.Id == id);
    }

    public void Dispose() => _connection.Dispose();
}
