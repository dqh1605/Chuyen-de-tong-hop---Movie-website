using System.Net;
using Xunit;

namespace MovieTicket.Tests;

// Kiểm thử hộp đen UC010 và UC011. Kết quả mong đợi lấy nguyên văn từ docs/test_case_hop_den.xlsx
public sealed class BlackBoxSubscriptionTests : IDisposable
{
    private readonly BlackBox _b = new();
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(30);
    public void Dispose() => _b.Dispose();

    private static string Location(HttpResponseMessage r) => r.Headers.Location?.ToString() ?? "";

    private int ActiveSubscription(int planId, TimeSpan endFromNow) =>
        _b.Db.AddSubscription(planId, Data.Enums.SubscriptionStatus.Active,
            DateTime.Now.AddDays(-5), DateTime.Now + endFromNow);

    private DateTime? LatestEnd()
    {
        using var db = _b.Db.NewContext();
        return db.UserSubscriptions.Where(s => s.UserId == TestDb.UserId && s.Status == Data.Enums.SubscriptionStatus.Active)
            .Max(s => s.EndDate);
    }

    // ----- UC010 -----
    [Fact]
    public async Task TC10_01_PlanList_OnlyActivePlans_WithNamePriceDuration()
    {
        var active = _b.Db.AddPlan(days: 45, price: 70000);
        var inactive = _b.Db.AddPlan(days: 99, price: 12345, active: false);

        var page = await _b.Page("/Subscription/Plans");

        Assert.Contains($"Plan {active.DurationDays}", page);
        Assert.Contains("45", page);
        Assert.DoesNotContain("Plan 99", page);
        _ = inactive;
    }

    [Fact]
    public async Task TC10_02_Subscribe_Success_Activated()
    {
        var plan = _b.Db.AddPlan(days: 30);

        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay);
        var back = await _b.Return(pay);

        Assert.Equal(Data.Enums.PaymentStatus.Success, _b.Transaction(pay.TxnRef!).Status);
        Assert.Equal(Data.Enums.SubscriptionStatus.Active, _b.Db.Subscription(_b.Transaction(pay.TxnRef!).SubscriptionId!.Value).Status);
        Assert.Contains("/Subscription/My", Location(back));
    }

    [Fact]
    public async Task TC10_03_PlanDeactivatedAfterListOpened_NotAvailable_NoVnPay()
    {
        var plan = _b.Db.AddPlan();
        _b.Db.AddPlan(); // gói khác còn bán để trang gói có form
        await _b.Page("/Subscription/Plans");
        _b.SetPlanActive(plan.Id, false);

        var pay = await _b.Subscribe(plan.Id);

        Assert.False(pay.WentToVnPay);
        Assert.Contains("/Subscription/Plans", Location(pay.Response));
        Assert.Empty(_b.Transactions());
    }

    [Fact]
    public async Task TC10_04_UnknownPlan_NotAvailable()
    {
        _b.Db.AddPlan();

        var pay = await _b.Subscribe(99999);

        Assert.False(pay.WentToVnPay);
        Assert.Contains("/Subscription/Plans", Location(pay.Response));
    }

    [Fact]
    public async Task TC10_05_PaymentFailed_Cancelled_PlansShownAgain()
    {
        var plan = _b.Db.AddPlan();
        var pay = await _b.Subscribe(plan.Id);
        var subId = _b.Transaction(pay.TxnRef!).SubscriptionId!.Value;

        await _b.Ipn(pay, code: "24");
        var back = await _b.Return(pay, code: "24");

        Assert.Equal(Data.Enums.SubscriptionStatus.Cancelled, _b.Db.Subscription(subId).Status);
        Assert.False(await HasActive());
        Assert.Contains("/Subscription/Plans", Location(back));
    }

    [Fact]
    public async Task TC10_06_WrongSignature_NotActivated_NoAccess()
    {
        var plan = _b.Db.AddPlan();
        var pay = await _b.Subscribe(plan.Id);
        var subId = _b.Transaction(pay.TxnRef!).SubscriptionId!.Value;

        var movie = _b.AddMovie(access: Data.Enums.MovieAccessType.Subscription);

        var code = await _b.Ipn(pay, tamper: true);

        Assert.NotEqual("00", code);
        Assert.Equal(Data.Enums.SubscriptionStatus.Pending, _b.Db.Subscription(subId).Status);
        Assert.Equal(HttpStatusCode.Forbidden, await _b.Watch(movie));
    }

    [Fact]
    public async Task TC10_07_SubscribeWhileActive_ContinuesFromEnd()
    {
        var plan = _b.Db.AddPlan(days: 30);
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);

        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay);

        Assert.Equal(h.AddDays(30), LatestEnd()!.Value, Tolerance);
    }

    [Theory]
    [InlineData(60, HttpStatusCode.OK)]            // H - 1 phút
    [InlineData(0, HttpStatusCode.Forbidden)]      // H
    [InlineData(-60, HttpStatusCode.Forbidden)]    // H + 1 phút
    public async Task TC10_08_WatchAroundExpiry(int secondsUntilH, HttpStatusCode expected)
    {
        var movie = _b.AddMovie(access: Data.Enums.MovieAccessType.Subscription);
        _b.Db.AddSubscription(_b.Db.AddPlan().Id, Data.Enums.SubscriptionStatus.Active,
            DateTime.Now.AddDays(-30), DateTime.Now.AddSeconds(secondsUntilH));

        Assert.Equal(expected, await _b.Watch(movie));
    }

    [Fact]
    public async Task TC10_09_PlanDeactivatedWhilePaying_StillActivated()
    {
        var plan = _b.Db.AddPlan();
        var pay = await _b.Subscribe(plan.Id);
        var subId = _b.Transaction(pay.TxnRef!).SubscriptionId!.Value;
        _b.SetPlanActive(plan.Id, false);

        await _b.Ipn(pay);

        Assert.Equal(Data.Enums.SubscriptionStatus.Active, _b.Db.Subscription(subId).Status);
    }

    [Fact]
    public async Task TC10_10_PaidBeforeDeactivation_StaysActive()
    {
        var plan = _b.Db.AddPlan();
        var pay = await _b.Subscribe(plan.Id);
        var subId = _b.Transaction(pay.TxnRef!).SubscriptionId!.Value;
        await _b.Ipn(pay);

        _b.SetPlanActive(plan.Id, false);

        Assert.Equal(Data.Enums.SubscriptionStatus.Active, _b.Db.Subscription(subId).Status);
        Assert.True(await HasActive());
    }

    // ----- UC011 -----
    [Fact]
    public async Task TC11_01_NeverSubscribed_ShowsNotSubscribedWithPlansLink()
    {
        var page = await _b.Page("/Subscription/My");

        Assert.Contains("/Subscription/Plans", page);
        Assert.DoesNotContain("Active until", page);
        Assert.DoesNotContain("Renew", page);
    }

    [Fact]
    public async Task TC11_02_ActiveSubscription_ShowsPlanAndEndDate()
    {
        var plan = _b.Db.AddPlan(days: 30);
        var end = DateTime.Now.AddDays(12);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-18), end);

        var page = await _b.Page("/Subscription/My");

        Assert.Contains(plan.Name, page);
        Assert.Contains(end.ToString("dd MMM yyyy"), page);
        Assert.Contains("Active", page);
    }

    [Fact]
    public async Task TC11_03_Renew_Success_EndIsHPlusD()
    {
        var plan = _b.Db.AddPlan(days: 30);
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);

        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay);
        var back = await _b.Return(pay);

        Assert.Equal(h.AddDays(30), LatestEnd()!.Value, Tolerance);
        Assert.Contains("/Subscription/My", Location(back));
    }

    [Fact]
    public async Task TC11_04_Renew_PaymentFailed_EndStaysH_BackToPlans()
    {
        var plan = _b.Db.AddPlan();
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);
        var pay = await _b.Subscribe(plan.Id);

        await _b.Ipn(pay, code: "24");
        var back = await _b.Return(pay, code: "24");

        Assert.Equal(h, LatestEnd()!.Value, Tolerance);
        Assert.Contains("/Subscription/Plans", Location(back));
    }

    [Fact]
    public async Task TC11_05_Renew_WrongSignature_EndStaysH_BackToPlans()
    {
        var plan = _b.Db.AddPlan();
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);
        var pay = await _b.Subscribe(plan.Id);

        await _b.Ipn(pay, tamper: true);
        var back = await _b.Return(pay, tamper: true);

        Assert.Equal(h, LatestEnd()!.Value, Tolerance);
        Assert.Contains("/Subscription/Plans", Location(back));
    }

    [Fact]
    public async Task TC11_06_AfterFailedRenewal_StillShowsActiveSubscription()
    {
        var plan = _b.Db.AddPlan();
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);
        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay, code: "24");

        var page = await _b.Page("/Subscription/My");

        Assert.Contains(plan.Name, page);
        Assert.Contains(h.ToString("dd MMM yyyy"), page);
    }

    [Theory]
    [InlineData(Data.Enums.SubscriptionStatus.Active)]
    [InlineData(Data.Enums.SubscriptionStatus.Expired)]
    public async Task TC11_07_RenewExpired_CountsFromActivationTime(Data.Enums.SubscriptionStatus status)
    {
        var plan = _b.Db.AddPlan(days: 30);
        _b.Db.AddSubscription(plan.Id, status, DateTime.Now.AddDays(-40), DateTime.Now.AddDays(-10));

        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay);

        Assert.Equal(DateTime.Now.AddDays(30), LatestEnd()!.Value, Tolerance);
    }

    [Theory]
    [InlineData(60)]   // H - 1 phút: hạn mới = H + D
    [InlineData(0)]    // H
    [InlineData(-60)]  // H + 1 phút
    public async Task TC11_08_RenewAroundExpiry(int secondsUntilH)
    {
        var plan = _b.Db.AddPlan(days: 30);
        var h = DateTime.Now.AddSeconds(secondsUntilH);
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-30), h);

        var pay = await _b.Subscribe(plan.Id);
        await _b.Ipn(pay);

        var expected = secondsUntilH > 0 ? h.AddDays(30) : DateTime.Now.AddDays(30);
        Assert.Equal(expected, LatestEnd()!.Value, Tolerance);
    }

    [Fact]
    public async Task TC11_09_RenewDeactivatedPlan_NotAllowed_NoVnPay()
    {
        var plan = _b.Db.AddPlan();
        _b.Db.AddPlan(); // gói khác còn bán
        _b.Db.AddSubscription(plan.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), DateTime.Now.AddDays(10));
        _b.SetPlanActive(plan.Id, false);

        var pay = await _b.Subscribe(plan.Id);

        Assert.False(pay.WentToVnPay);
        Assert.Empty(_b.Transactions());
    }

    [Theory]
    [InlineData(Data.Enums.SubscriptionStatus.Pending)]
    [InlineData(Data.Enums.SubscriptionStatus.Cancelled)]
    public async Task TC11_10_OnlyPendingOrCancelled_TreatedAsNeverSubscribed(Data.Enums.SubscriptionStatus status)
    {
        var plan = _b.Db.AddPlan();
        _b.Db.AddSubscription(plan.Id, status);

        var page = await _b.Page("/Subscription/My");

        Assert.Contains("/Subscription/Plans", page);
        Assert.DoesNotContain(plan.Name, page);
        Assert.DoesNotContain("Active until", page);
    }

    [Fact]
    public async Task TC11_11_ChangePlanAndRenewTwice_Accumulates()
    {
        var current = _b.Db.AddPlan(days: 30);
        var plan2 = _b.Db.AddPlan(days: 60);
        var plan3 = _b.Db.AddPlan(days: 90);
        var h = DateTime.Now.AddDays(10);
        _b.Db.AddSubscription(current.Id, Data.Enums.SubscriptionStatus.Active, DateTime.Now.AddDays(-20), h);

        var first = await _b.Subscribe(plan2.Id);
        await _b.Ipn(first);
        var second = await _b.Subscribe(plan3.Id);
        await _b.Ipn(second);

        Assert.Equal(h.AddDays(60 + 90), LatestEnd()!.Value, Tolerance);
    }

    private async Task<bool> HasActive()
    {
        var page = await _b.Page("/Subscription/My");
        return page.Contains("Active until");
    }
}
