using MovieTicket.Data.Enums;
using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Models
{
    public class UserSubscription
    {
        [Key]
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public int PlanId { get; set; }
        public SubscriptionPlan Plan { get; set; } = null!;

        // Chỉ được gán khi thanh toán thành công
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
