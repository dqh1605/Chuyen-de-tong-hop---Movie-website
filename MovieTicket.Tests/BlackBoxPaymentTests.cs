using System.Net;
using MovieTicket.Data.Enums;
using Xunit;

namespace MovieTicket.Tests;

// Kiểm thử hộp đen UC005. Kết quả mong đợi lấy nguyên văn từ bảng test case đã duyệt
// (docs/test_case_hop_den.xlsx), không suy ra từ mã nguồn
public sealed class BlackBoxPaymentTests : IDisposable
{
    private readonly BlackBox _b = new();
    public void Dispose() => _b.Dispose();

    private static string Location(HttpResponseMessage r) => r.Headers.Location?.ToString() ?? "";

    [Fact]
    public async Task TC05_01_OneMovie_PaymentSuccess()
    {
        var movie = _b.AddMovie();
        _b.AddToCart(new[] { movie });

        var pay = await _b.PayCart();
        await _b.Ipn(pay);
        var back = await _b.Return(pay);

        Assert.Equal(PaymentStatus.Success, _b.Transaction(pay.TxnRef!).Status);
        Assert.Equal(1, _b.OrderItemCount());
        Assert.Empty(_b.CartMovieIds());
        Assert.Contains("/Orders/OrderCompleted", Location(back));
        Assert.Equal(HttpStatusCode.OK, await _b.Watch(movie));
    }

    [Fact]
    public async Task TC05_02_TwoMovies_BothPurchased()
    {
        var movies = new[] { _b.AddMovie(), _b.AddMovie() };
        _b.AddToCart(movies);

        var pay = await _b.PayCart();
        await _b.Ipn(pay);
        var back = await _b.Return(pay);

        Assert.Equal(2, _b.OrderItemCount());
        Assert.Contains("/Orders/OrderCompleted", Location(back));
        foreach (var m in movies) Assert.Equal(HttpStatusCode.OK, await _b.Watch(m));
    }

    [Fact]
    public async Task TC05_03_EmptyCart_NoVnPay()
    {
        var pay = await _b.PayCart();

        Assert.False(pay.WentToVnPay);
        Assert.Empty(_b.Transactions());
        // "Báo giỏ hàng trống": trang giỏ hàng phải cho người dùng biết giỏ trống
        var page = await _b.Page("/Orders/ShoppingCart");
        Assert.Matches("(?i)empty|trống", page);
    }

    [Fact]
    public async Task TC05_04_RemoveOne_OnlyRemainingPurchased()
    {
        var kept = _b.AddMovie();
        var removed = _b.AddMovie();
        _b.AddToCart(new[] { kept, removed });
        await _b.RemoveFromCart(removed);

        var pay = await _b.PayCart();
        await _b.Ipn(pay);

        Assert.Equal(new[] { kept }, _b.PurchasedMovieIds());
        Assert.Equal(HttpStatusCode.OK, await _b.Watch(kept));
        Assert.Equal(HttpStatusCode.Forbidden, await _b.Watch(removed));
    }

    [Fact]
    public async Task TC05_05_RemoveAll_ThenPay_EmptyCart()
    {
        var movie = _b.AddMovie();
        _b.AddToCart(new[] { movie });
        await _b.RemoveFromCart(movie);

        var pay = await _b.PayCart();

        Assert.False(pay.WentToVnPay);
        Assert.Empty(_b.Transactions());
        var page = await _b.Page("/Orders/ShoppingCart");
        Assert.Matches("(?i)empty|trống", page);
    }

    [Fact]
    public async Task TC05_06_PaymentFailed_CartKept()
    {
        var movie = _b.AddMovie();
        _b.AddToCart(new[] { movie });

        var pay = await _b.PayCart();
        await _b.Ipn(pay, code: "24");
        var back = await _b.Return(pay, code: "24");

        Assert.Equal(PaymentStatus.Failed, _b.Transaction(pay.TxnRef!).Status);
        Assert.Equal(0, _b.OrderItemCount());
        Assert.Equal(new[] { movie }, _b.CartMovieIds());
        // "báo lỗi, hiển thị lại giỏ"
        Assert.Contains("/Orders/ShoppingCart", Location(back));
    }

    [Fact]
    public async Task TC05_07_WrongSignature_OrderFailed_NoAccess()
    {
        var movie = _b.AddMovie();
        _b.AddToCart(new[] { movie });
        var pay = await _b.PayCart();

        var code = await _b.Ipn(pay, tamper: true);

        Assert.NotEqual("00", code);
        Assert.Equal(PaymentStatus.Failed, _b.Transaction(pay.TxnRef!).Status);
        Assert.Equal(HttpStatusCode.Forbidden, await _b.Watch(movie));
    }

    [Fact]
    public async Task TC05_08_HundredMovies_AllPurchased()
    {
        var movies = Enumerable.Range(0, 100).Select(_ => _b.AddMovie()).ToList();
        _b.AddToCart(movies);

        var pay = await _b.PayCart();
        await _b.Ipn(pay);

        Assert.True(pay.WentToVnPay);
        Assert.Equal(100, _b.OrderItemCount());
    }

    [Fact]
    public async Task TC05_09_MovieNoLongerBuyable_BlocksOrder_RemovesThatMovie()
    {
        var other = _b.AddMovie();
        var changed = _b.AddMovie();
        _b.AddToCart(new[] { other, changed });
        _b.SetAccess(changed, MovieAccessType.Subscription);

        var pay = await _b.PayCart();

        Assert.False(pay.WentToVnPay);
        Assert.Empty(_b.Transactions());
        Assert.Equal(new[] { other }, _b.CartMovieIds());
    }

    [Fact(Skip = "TC05-10 cần đợi 5 phút hoặc đồng hồ giả; hệ thống chưa có cơ chế tự hủy giao dịch. Kiểm thử thủ công")]
    public Task TC05_10_AbandonedPayment_CancelledAfterFiveMinutes() => Task.CompletedTask;

    [Fact(Skip = "TC05-11 cần xác nhận lại kỳ vọng: khách đã trả tiền nhưng thanh toán bị hủy là mâu thuẫn")]
    public Task TC05_11_ReturnBeforeIpn() => Task.CompletedTask;

    [Fact]
    public async Task TC05_12_CartChangedWhilePaying_AllCartCleared_NewMovieNoAccess()
    {
        var paid = _b.AddMovie();
        var added = _b.AddMovie();
        _b.AddToCart(new[] { paid });
        var pay = await _b.PayCart();
        _b.AddToCart(new[] { added }); // thêm phim ở tab khác khi đang ở trang VnPay

        await _b.Ipn(pay);

        Assert.Empty(_b.CartMovieIds());
        Assert.Equal(HttpStatusCode.OK, await _b.Watch(paid));
        Assert.Equal(HttpStatusCode.Forbidden, await _b.Watch(added));
    }
}
