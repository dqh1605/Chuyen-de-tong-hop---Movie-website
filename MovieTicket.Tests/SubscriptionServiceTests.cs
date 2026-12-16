using MovieTicket.Data.Enums;
using MovieTicket.Data.Services;
using Xunit;

namespace MovieTicket.Tests;

public sealed class SubscriptionServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(10);

    private SubscriptionService Service() => new(_db.NewContext());

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreatePending_ActivePlan_CreatesPendingWithoutDates()
    {
        var plan = _db.AddPlan();

        var sub = await Service().CreatePendingSubscriptionAsync(TestDb.UserId, plan.Id);

        Assert.NotNull(sub);
        var saved = _db.Subscription(sub!.Id);
        Assert.Equal(SubscriptionStatus.Pending, saved.Status);
        Assert.Null(saved.StartDate);
        Assert.Null(saved.EndDate);
    }

    [Fact]
    public async Task CreatePending_InactivePlan_ReturnsNull()
    {
        var plan = _db.AddPlan(active: false);

        Assert.Null(await Service().CreatePendingSubscriptionAsync(TestDb.UserId, plan.Id));
    }

    [Fact]
    public async Task Activate_NoCurrentSubscription_StartsNow()
    {
        var id = _db.AddSubscription(_db.AddPlan(days: 30).Id);

        await Service().ActivateAsync(id);

        var sub = _db.Subscription(id);
        Assert.Equal(SubscriptionStatus.Active, sub.Status);
        Assert.Equal(DateTime.Now, sub.StartDate!.Value, Tolerance);
        Assert.Equal(sub.StartDate.Value.AddDays(30), sub.EndDate);
    }

    [Fact]
    public async Task Activate_WithCurrentSubscription_StartsWhenCurrentEnds()
    {
        var plan = _db.AddPlan(days: 30);
        var currentEnd = DateTime.Now.AddDays(10);
        _db.AddSubscription(plan.Id, SubscriptionStatus.Active, DateTime.Now.AddDays(-20), currentEnd);
        var id = _db.AddSubscription(plan.Id);

        await Service().ActivateAsync(id);

        var sub = _db.Subscription(id);
        Assert.Equal(currentEnd, sub.StartDate);
        Assert.Equal(currentEnd.AddDays(30), sub.EndDate);
    }

    [Fact]
    public async Task Activate_CalledTwice_DoesNotChangeDates()
    {
        var id = _db.AddSubscription(_db.AddPlan().Id);
        await Service().ActivateAsync(id);
        var first = _db.Subscription(id);

        await Service().ActivateAsync(id);

        var second = _db.Subscription(id);
        Assert.Equal(first.StartDate, second.StartDate);
        Assert.Equal(first.EndDate, second.EndDate);
    }

    [Theory]
    [InlineData(SubscriptionStatus.Pending, SubscriptionStatus.Cancelled)]
    [InlineData(SubscriptionStatus.Active, SubscriptionStatus.Active)]
    public async Task MarkFailed_OnlyCancelsPending(SubscriptionStatus before, SubscriptionStatus after)
    {
        var id = _db.AddSubscription(_db.AddPlan().Id, before);

        await Service().MarkFailedAsync(id);

        Assert.Equal(after, _db.Subscription(id).Status);
    }

    [Theory]
    [InlineData(-10, 10, true)]   // đang hiệu lực
    [InlineData(5, 35, false)]    // chưa bắt đầu
    [InlineData(-40, -10, false)] // đã hết hạn
    public async Task HasActive_DependsOnDateRange(int startOffset, int endOffset, bool expected)
    {
        _db.AddSubscription(_db.AddPlan().Id, SubscriptionStatus.Active,
            DateTime.Now.AddDays(startOffset), DateTime.Now.AddDays(endOffset));

        Assert.Equal(expected, await Service().HasActiveSubscriptionAsync(TestDb.UserId));
    }

    [Fact]
    public async Task GetInfo_MarksOverdueAsExpired()
    {
        var id = _db.AddSubscription(_db.AddPlan().Id, SubscriptionStatus.Active,
            DateTime.Now.AddDays(-40), DateTime.Now.AddDays(-10));

        var info = await Service().GetUserSubscriptionInfoAsync(TestDb.UserId);

        Assert.False(info.HasActive);
        Assert.Equal(SubscriptionStatus.Expired, _db.Subscription(id).Status);
    }
}
