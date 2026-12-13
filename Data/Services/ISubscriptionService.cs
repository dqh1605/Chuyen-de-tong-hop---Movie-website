using MovieTicket.Data.ViewModels;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public interface ISubscriptionService
    {
        Task<List<SubscriptionPlan>> GetPlansAsync(bool onlyActive);
        Task<SubscriptionPlan?> GetPlanByIdAsync(int id);

        // Tạo thuê bao ở trạng thái Pending. Trả về null nếu gói không tồn tại hoặc đã ngừng bán
        Task<UserSubscription?> CreatePendingSubscriptionAsync(string userId, int planId);

        // Kích hoạt sau khi thanh toán thành công: nếu còn hạn thì nối tiếp thời hạn hiện có
        Task ActivateAsync(int subscriptionId);

        // Đánh dấu thanh toán thất bại
        Task MarkFailedAsync(int subscriptionId);

        Task<bool> HasActiveSubscriptionAsync(string userId);
        Task<SubscriptionInfoVM> GetUserSubscriptionInfoAsync(string userId);

        // Quản lý gói (Admin)
        Task AddPlanAsync(SubscriptionPlan plan);
        Task<bool> UpdatePlanAsync(SubscriptionPlan plan);
        Task<bool> DeactivatePlanAsync(int id);
    }
}
