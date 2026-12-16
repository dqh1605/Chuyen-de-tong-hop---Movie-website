using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using MovieTicket.Data.Enums;
using MovieTicket.Data.Services;
using MovieTicket.Models;
using Xunit;

namespace MovieTicket.Tests;

public sealed class PaymentServiceTests : IDisposable
{
    private const int Amount = 50000;
    private const long PaidX100 = Amount * 100L;
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private PaymentService Service(ISubscriptionService? subscriptions = null)
    {
        var context = _db.NewContext();
        var users = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        users.Setup(u => u.FindByIdAsync(TestDb.UserId))
             .ReturnsAsync(new ApplicationUser { Id = TestDb.UserId, Email = "user-1@test.local" });

        return new PaymentService(context, new OrderService(context),
            subscriptions ?? new SubscriptionService(context), users.Object);
    }

    private async Task<(PaymentTransaction Txn, int SubId)> PendingSubscriptionPayment()
    {
        var subId = _db.AddSubscription(_db.AddPlan(price: Amount).Id);
        var txn = await Service().CreateSubscriptionTransactionAsync(TestDb.UserId, Amount, subId);
        return (txn, subId);
    }

    private PaymentTransaction Saved(int id)
    {
        using var db = _db.NewContext();
        return db.PaymentTransactions.AsNoTracking().Single(t => t.Id == id);
    }

    [Fact]
    public async Task Process_UnknownReference_ReturnsNotFound()
    {
        var result = await Service().ProcessResultAsync("999", true, PaidX100, "1", null);

        Assert.Equal(PaymentOutcome.NotFound, result.Outcome);
    }

    [Theory]
    [InlineData(TestDb.OtherUserId, PaidX100, PaymentOutcome.WrongUser)]
    [InlineData(TestDb.UserId, PaidX100 - 1, PaymentOutcome.AmountMismatch)]
    public async Task Process_InvalidRequest_ChangesNothing(string userId, long paid, PaymentOutcome expected)
    {
        var (txn, subId) = await PendingSubscriptionPayment();

        var result = await Service().ProcessResultAsync(txn.TxnRef, true, paid, "1", userId);

        Assert.Equal(expected, result.Outcome);
        Assert.Equal(PaymentStatus.Pending, Saved(txn.Id).Status);
        Assert.Equal(SubscriptionStatus.Pending, _db.Subscription(subId).Status);
    }

    [Fact]
    public async Task Process_Success_ActivatesSubscription()
    {
        var (txn, subId) = await PendingSubscriptionPayment();

        var result = await Service().ProcessResultAsync(txn.TxnRef, true, PaidX100, "123", TestDb.UserId);

        Assert.Equal(PaymentOutcome.Success, result.Outcome);
        var saved = Saved(txn.Id);
        Assert.Equal(PaymentStatus.Success, saved.Status);
        Assert.Equal("123", saved.VnPayTransactionNo);
        Assert.NotNull(saved.PaidAt);
        Assert.Equal(SubscriptionStatus.Active, _db.Subscription(subId).Status);
    }

    [Fact]
    public async Task Process_PaymentFailed_CancelsSubscription()
    {
        var (txn, subId) = await PendingSubscriptionPayment();

        var result = await Service().ProcessResultAsync(txn.TxnRef, false, PaidX100, "123", null);

        Assert.Equal(PaymentOutcome.Failed, result.Outcome);
        Assert.Null(Saved(txn.Id).PaidAt);
        Assert.Equal(SubscriptionStatus.Cancelled, _db.Subscription(subId).Status);
    }

    [Fact]
    public async Task Process_CalledTwice_ProcessesOnce()
    {
        var (txn, subId) = await PendingSubscriptionPayment();
        await Service().ProcessResultAsync(txn.TxnRef, true, PaidX100, "123", null);
        var end = _db.Subscription(subId).EndDate;

        var second = await Service().ProcessResultAsync(txn.TxnRef, true, PaidX100, "123", null);

        Assert.Equal(PaymentOutcome.AlreadyProcessed, second.Outcome);
        Assert.Equal(end, _db.Subscription(subId).EndDate);
    }

    [Fact]
    public async Task Process_CartSuccess_CreatesOrderAndRemovesOnlyPaidItems()
    {
        int paidId, keptId;
        using (var db = _db.NewContext())
        {
            var producer = new Producer { FullName = "P", Bio = "B", ProfilePictureURL = "u" };
            Movie NewMovie(string name) => new()
            {
                Name = name, Description = "d", ImageURL = "u", Price = Amount, Producer = producer
            };
            var paid = NewMovie("paid");
            var kept = NewMovie("kept");
            db.ShoppingCartItems.AddRange(
                new ShoppingCartItem { Movie = paid, UserId = TestDb.UserId },
                new ShoppingCartItem { Movie = kept, UserId = TestDb.UserId });
            db.SaveChanges();
            (paidId, keptId) = (paid.Id, kept.Id);
        }
        var txn = await Service().CreateOrderTransactionAsync(TestDb.UserId, Amount, new[] { paidId });

        await Service().ProcessResultAsync(txn.TxnRef, true, PaidX100, "123", null);

        using var check = _db.NewContext();
        Assert.Equal(paidId, check.OrderItems.Single().MovieId);
        Assert.Equal(keptId, check.ShoppingCartItems.Include(c => c.Movie).Single().Movie.Id);
    }

    [Fact]
    public async Task Process_ActivationThrows_TransactionStaysPending()
    {
        var (txn, _) = await PendingSubscriptionPayment();
        var broken = new Mock<ISubscriptionService>();
        broken.Setup(s => s.ActivateAsync(It.IsAny<int>())).ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Service(broken.Object).ProcessResultAsync(txn.TxnRef, true, PaidX100, "123", null));

        Assert.Equal(PaymentStatus.Pending, Saved(txn.Id).Status);
    }
}