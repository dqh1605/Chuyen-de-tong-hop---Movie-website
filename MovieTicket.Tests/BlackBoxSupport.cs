using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MovieTicket.Data.Enums;
using MovieTicket.Models;

namespace MovieTicket.Tests;

// Các lớp test chạy song song nên việc tạo file video giả phải có khóa
public static class TestFiles
{
    private static readonly object Gate = new();

    public static void EnsureVideo()
    {
        lock (Gate)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "VideosStorage");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "1.mp4");
            if (!File.Exists(file)) File.WriteAllBytes(file, new byte[] { 0, 1, 2, 3 });
        }
    }
}

public static class TestVnPay
{
    public const string Secret = "test-hash-secret";

    // Tạo chuỗi query giống VnPay gửi về, có chữ ký HMAC SHA512
    public static string SignedQuery(string txnRef, long amountX100, string responseCode, bool tamper = false)
    {
        var data = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = amountX100.ToString(),
            ["vnp_OrderInfo"] = "test",
            ["vnp_ResponseCode"] = responseCode,
            ["vnp_TransactionNo"] = "123456",
            ["vnp_TransactionStatus"] = responseCode,
            ["vnp_TxnRef"] = txnRef
        };
        string Encode(IDictionary<string, string> d) =>
            string.Join("&", d.Select(kv => WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value)));

        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(Secret));
        var hash = string.Concat(hmac.ComputeHash(Encoding.UTF8.GetBytes(Encode(data))).Select(b => b.ToString("x2")));
        if (tamper) data["vnp_Amount"] = (amountX100 + 100).ToString(); // sửa dữ liệu sau khi ký
        return Encode(data) + "&vnp_SecureHash=" + hash;
    }
}

public sealed class Paying
{
    public HttpResponseMessage Response { get; init; } = null!;
    public string? TxnRef { get; init; }
    public long AmountX100 { get; init; }
    public bool WentToVnPay => TxnRef != null;
}

// Dựng tình huống và gửi request như người dùng thật; không chứa kết quả mong đợi
public sealed class BlackBox : IDisposable
{
    public TestWebApp App { get; } = new();
    private readonly Dictionary<string, HttpClient> _clients = new();
    private Producer? _producer;

    public BlackBox() => TestFiles.EnsureVideo();

    public TestDb Db => App.Db;

    public HttpClient Client(string userId = TestDb.UserId)
    {
        if (!_clients.TryGetValue(userId, out var c)) _clients[userId] = c = App.ClientFor(userId);
        return c;
    }

    // ---------- Dữ liệu ----------
    public int AddMovie(int price = 50000, MovieAccessType access = MovieAccessType.PayPerView)
    {
        using var db = Db.NewContext();
        _producer ??= new Producer { FullName = "P", Bio = "B", ProfilePictureURL = "u" };
        if (_producer.Id == 0) { db.Producers.Add(_producer); db.SaveChanges(); }
        var m = new Movie
        {
            Name = "m" + Guid.NewGuid().ToString("N")[..6], Description = "d", ImageURL = "u", Price = price,
            AccessType = access, StartDate = DateTime.Now.AddDays(-20), EndDate = DateTime.Now.AddDays(20),
            ProducerId = _producer.Id
        };
        db.Movies.Add(m);
        db.SaveChanges();
        return m.Id;
    }

    public void SetAccess(int movieId, MovieAccessType access)
    {
        using var db = Db.NewContext();
        db.Movies.Single(m => m.Id == movieId).AccessType = access;
        db.SaveChanges();
    }

    public void AddToCart(IEnumerable<int> movieIds, string userId = TestDb.UserId)
    {
        using var db = Db.NewContext();
        foreach (var id in movieIds) db.ShoppingCartItems.Add(new ShoppingCartItem { Movie = db.Movies.Find(id)!, UserId = userId });
        db.SaveChanges();
    }

    public List<int> CartMovieIds(string userId = TestDb.UserId)
    {
        using var db = Db.NewContext();
        return db.ShoppingCartItems.Where(c => c.UserId == userId).Select(c => c.Movie.Id).ToList();
    }

    public void SetPlanActive(int planId, bool active)
    {
        using var db = Db.NewContext();
        db.SubscriptionPlans.Single(p => p.Id == planId).IsActive = active;
        db.SaveChanges();
    }

    public List<PaymentTransaction> Transactions()
    {
        using var db = Db.NewContext();
        return db.PaymentTransactions.ToList();
    }

    public PaymentTransaction Transaction(string txnRef) => Transactions().Single(t => t.TxnRef == txnRef);

    public int OrderItemCount(string userId = TestDb.UserId)
    {
        using var db = Db.NewContext();
        return db.OrderItems.Count(i => db.Orders.Any(o => o.Id == i.OrderId && o.UserId == userId));
    }

    public List<int> PurchasedMovieIds(string userId = TestDb.UserId)
    {
        using var db = Db.NewContext();
        return db.OrderItems.Where(i => db.Orders.Any(o => o.Id == i.OrderId && o.UserId == userId))
            .Select(i => i.MovieId).ToList();
    }

    // ---------- Hành động của người dùng ----------
    public async Task<HttpStatusCode> Watch(int movieId, string userId = TestDb.UserId)
    {
        using var r = await Client(userId).GetAsync($"/Movie/StreamVideo/{movieId}");
        return r.StatusCode;
    }

    public async Task<HttpResponseMessage> RemoveFromCart(int movieId) =>
        await Client().GetAsync($"/Orders/RemoveItemFromShoppingCart/{movieId}");

    public async Task<Paying> PayCart() =>
        Read(await Client().PostAsync("/Payment/CreatePaymentUrlVnpay", new FormUrlEncodedContent(new Dictionary<string, string>())));

    public async Task<Paying> Subscribe(int planId)
    {
        var client = Client();
        // Lấy mã chống giả mạo từ trang các gói, như trình duyệt thật
        var html = await client.GetStringAsync("/Subscription/Plans");
        var token = Regex.Match(html, "__RequestVerificationToken[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["planId"] = planId.ToString(), ["__RequestVerificationToken"] = token
        });
        return Read(await client.PostAsync("/Subscription/Subscribe", form));
    }

    private static Paying Read(HttpResponseMessage r)
    {
        var loc = r.Headers.Location?.ToString() ?? "";
        if (!loc.Contains("vnp_TxnRef")) return new Paying { Response = r };
        var q = System.Web.HttpUtility.ParseQueryString(new Uri(loc, UriKind.RelativeOrAbsolute).IsAbsoluteUri
            ? new Uri(loc).Query : loc[loc.IndexOf('?')..]);
        return new Paying { Response = r, TxnRef = q["vnp_TxnRef"], AmountX100 = long.Parse(q["vnp_Amount"]!) };
    }

    // VnPay gọi IPN; trả về RspCode
    public async Task<string> Ipn(Paying p, string code = "00", bool tamper = false)
    {
        using var anonymous = App.ClientFor();
        var body = await anonymous.GetStringAsync("/Payment/VnPayIpn?" + TestVnPay.SignedQuery(p.TxnRef!, p.AmountX100, code, tamper));
        return Regex.Match(body, "\"RspCode\":\"(\\d+)\"").Groups[1].Value;
    }

    // Trình duyệt của khách quay về website
    public async Task<HttpResponseMessage> Return(Paying p, string code = "00", bool tamper = false) =>
        await Client().GetAsync("/Payment/PaymentCallbackVnpay?" + TestVnPay.SignedQuery(p.TxnRef!, p.AmountX100, code, tamper));

    public async Task<string> Page(string url) => await Client().GetStringAsync(url);

    public void Dispose()
    {
        foreach (var c in _clients.Values) c.Dispose();
        App.Dispose();
    }
}
