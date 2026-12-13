using MovieTicket.Data.Enums;
using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Models
{
    public class PaymentTransaction
    {
        [Key]
        public int Id { get; set; }

        // Mã giao dịch gửi cho VNPAY (vnp_TxnRef), chỉ gồm chữ số
        [Required]
        [MaxLength(40)]
        public string TxnRef { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public PaymentType PaymentType { get; set; }

        // Số tiền (VND), do server tính, không lấy từ trình duyệt
        public int Amount { get; set; }

        // Thanh toán thuê bao
        public int? SubscriptionId { get; set; }
        public UserSubscription? Subscription { get; set; }

        // Thanh toán giỏ hàng: danh sách mã phim, ví dụ "1,4,7"
        [MaxLength(500)]
        public string? ItemIds { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        [MaxLength(40)]
        public string? VnPayTransactionNo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }
    }
}
