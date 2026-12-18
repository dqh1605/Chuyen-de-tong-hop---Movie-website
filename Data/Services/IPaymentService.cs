using MovieTicket.Data.Enums;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public enum PaymentOutcome
    {
        Success,          // thanh toán thành công và đã xử lý xong
        Failed,           // VNPAY báo thất bại
        AlreadyProcessed, // giao dịch đã được xử lý trước đó
        NotFound,         // không có giao dịch này
        WrongUser,        // giao dịch của người dùng khác
        AmountMismatch    // số tiền VNPAY báo về không khớp
    }

    public class PaymentProcessResult
    {
        public PaymentOutcome Outcome { get; set; }
        public PaymentTransaction? Transaction { get; set; }
    }

    public interface IPaymentService
    {
        Task<PaymentTransaction> CreateOrderTransactionAsync(string userId, int amount, IEnumerable<int> movieIds);
        Task<PaymentTransaction> CreateSubscriptionTransactionAsync(string userId, int amount, int subscriptionId);

        // Loại giao dịch của chính người dùng này, hoặc null nếu không có
        Task<PaymentType?> GetPaymentTypeAsync(string txnRef, string userId);

        // Xử lý kết quả VNPAY (dùng cho cả trang quay về và IPN). Gọi nhiều lần vẫn chỉ xử lý một lần
        Task<PaymentProcessResult> ProcessResultAsync(string txnRef, bool paymentSucceeded, long paidAmountX100,
            string? vnPayTransactionNo, string? currentUserId);
    }
}
