using Microsoft.EntityFrameworkCore;
using MovieTicket.Data.Enums;
using MovieTicket.Data.ViewModels;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly AppDBContext _context;

        public SubscriptionService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<List<SubscriptionPlan>> GetPlansAsync(bool onlyActive)
        {
            var query = _context.SubscriptionPlans.AsQueryable();
            if (onlyActive)
            {
                query = query.Where(p => p.IsActive);
            }

            return await query.OrderBy(p => p.DurationDays).ThenBy(p => p.Price).ToListAsync();
        }

        public async Task<SubscriptionPlan?> GetPlanByIdAsync(int id)
        {
            return await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<UserSubscription?> CreatePendingSubscriptionAsync(string userId, int planId)
        {
            var plan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId && p.IsActive);
            if (plan == null)
            {
                return null;
            }

            var subscription = new UserSubscription
            {
                UserId = userId,
                PlanId = plan.Id,
                Status = SubscriptionStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _context.UserSubscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            subscription.Plan = plan;
            return subscription;
        }

        public async Task ActivateAsync(int subscriptionId)
        {
            var subscription = await _context.UserSubscriptions
                .Include(s => s.Plan)
                .FirstOrDefaultAsync(s => s.Id == subscriptionId);

            // Chỉ kích hoạt thuê bao đang chờ, để gọi lại nhiều lần cũng không cộng thời hạn hai lần
            if (subscription == null || subscription.Status != SubscriptionStatus.Pending)
            {
                return;
            }

            var now = DateTime.Now;

            // Nếu người dùng còn thuê bao hiệu lực thì thời hạn mới bắt đầu ngay sau khi thuê bao đó kết thúc
            var latestEnd = await _context.UserSubscriptions
                .Where(s => s.UserId == subscription.UserId
                            && s.Status == SubscriptionStatus.Active
                            && s.EndDate > now)
                .MaxAsync(s => (DateTime?)s.EndDate);

            var start = latestEnd.HasValue && latestEnd.Value > now ? latestEnd.Value : now;

            subscription.StartDate = start;
            subscription.EndDate = start.AddDays(subscription.Plan.DurationDays);
            subscription.Status = SubscriptionStatus.Active;

            await _context.SaveChangesAsync();
        }

        public async Task MarkFailedAsync(int subscriptionId)
        {
            var subscription = await _context.UserSubscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId);
            if (subscription != null && subscription.Status == SubscriptionStatus.Pending)
            {
                subscription.Status = SubscriptionStatus.Cancelled;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> HasActiveSubscriptionAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return false;
            }

            var now = DateTime.Now;
            return await _context.UserSubscriptions.AnyAsync(s =>
                s.UserId == userId
                && s.Status == SubscriptionStatus.Active
                && s.StartDate <= now
                && s.EndDate >= now);
        }

        public async Task<SubscriptionInfoVM> GetUserSubscriptionInfoAsync(string userId)
        {
            var now = DateTime.Now;

            var subscriptions = await _context.UserSubscriptions
                .Include(s => s.Plan)
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            // Đánh dấu các thuê bao đã quá hạn
            bool changed = false;
            foreach (var s in subscriptions.Where(x => x.Status == SubscriptionStatus.Active && x.EndDate < now))
            {
                s.Status = SubscriptionStatus.Expired;
                changed = true;
            }
            if (changed)
            {
                await _context.SaveChangesAsync();
            }

            var activeOnes = subscriptions
                .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate >= now)
                .ToList();

            var current = activeOnes
                .Where(s => s.StartDate <= now)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefault();

            DateTime? activeUntil = activeOnes.Select(s => s.EndDate).Max();

            var info = new SubscriptionInfoVM
            {
                HasActive = current != null,
                CurrentPlanName = current?.Plan.Name,
                ActiveUntil = activeUntil,
                DaysLeft = activeUntil.HasValue ? (int)Math.Ceiling((activeUntil.Value - now).TotalDays) : 0,
                History = subscriptions
                    .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired)
                    .ToList()
            };

            var last = info.History.OrderByDescending(s => s.EndDate).FirstOrDefault();
            if (last != null && last.Plan.IsActive)
            {
                info.RenewPlanId = last.PlanId;
                info.RenewPlanName = last.Plan.Name;
            }

            return info;
        }

        public async Task AddPlanAsync(SubscriptionPlan plan)
        {
            _context.SubscriptionPlans.Add(plan);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> UpdatePlanAsync(SubscriptionPlan plan)
        {
            var existing = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == plan.Id);
            if (existing == null)
            {
                return false;
            }

            existing.Name = plan.Name;
            existing.Description = plan.Description;
            existing.Price = plan.Price;
            existing.DurationDays = plan.DurationDays;
            existing.IsActive = plan.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivatePlanAsync(int id)
        {
            var existing = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id);
            if (existing == null)
            {
                return false;
            }

            existing.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
