using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels
{
    public class SubscriptionInfoVM
    {
        public bool HasActive { get; set; }
        public string? CurrentPlanName { get; set; }
        public DateTime? ActiveUntil { get; set; }
        public int DaysLeft { get; set; }

        // Gói dùng cho nút gia hạn (gói gần nhất, nếu còn bán)
        public int? RenewPlanId { get; set; }
        public string? RenewPlanName { get; set; }

        public List<UserSubscription> History { get; set; } = new();
    }

    public class SubscriptionPlansVM
    {
        public List<SubscriptionPlan> Plans { get; set; } = new();
        public SubscriptionInfoVM? Info { get; set; }
    }
}
