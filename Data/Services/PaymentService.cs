using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieTicket.Data.Enums;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDBContext _context;
        private readonly IOrderService _orderService;
        private readonly ISubscriptionService _subscriptionService;
        private readonly UserManager<ApplicationUser> _userManager;

        public PaymentService(AppDBContext context, IOrderService orderService,
            ISubscriptionService subscriptionService, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _orderService = orderService;
            _subscriptionService = subscriptionService;
            _userManager = userManager;
        }

        public async Task<PaymentTransaction> CreateOrderTransactionAsync(string userId, int amount, IEnumerable<int> movieIds)
        {
            var transaction = new PaymentTransaction
            {
                TxnRef = DateTime.Now.Ticks.ToString(),
                UserId = userId,
                PaymentType = PaymentType.Order,
                Amount = amount,
                ItemIds = string.Join(",", movieIds),
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _context.PaymentTransactions.Add(transaction);
            await _context.SaveChangesAsync();
            return transaction;
        }

        public async Task<PaymentTransaction> CreateSubscriptionTransactionAsync(string userId, int amount, int subscriptionId)
        {
            var transaction = new PaymentTransaction
            {
                TxnRef = DateTime.Now.Ticks.ToString(),
                UserId = userId,
                PaymentType = PaymentType.Subscription,
                Amount = amount,
                SubscriptionId = subscriptionId,
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _context.PaymentTransactions.Add(transaction);
            await _context.SaveChangesAsync();
            return transaction;
        }

        public async Task<PaymentType?> GetPaymentTypeAsync(string txnRef, string userId)
        {
            return await _context.PaymentTransactions.AsNoTracking()
                .Where(t => t.TxnRef == txnRef && t.UserId == userId)
                .Select(t => (PaymentType?)t.PaymentType)
                .FirstOrDefaultAsync();
        }

        public async Task<PaymentProcessResult> ProcessResultAsync(string txnRef, bool paymentSucceeded,
            long paidAmountX100, string? vnPayTransactionNo, string? currentUserId)
        {
            var transaction = await _context.PaymentTransactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TxnRef == txnRef);

            if (transaction == null)
            {
                return new PaymentProcessResult { Outcome = PaymentOutcome.NotFound };
            }

            if (currentUserId != null && transaction.UserId != currentUserId)
            {
                return new PaymentProcessResult { Outcome = PaymentOutcome.WrongUser };
            }

            if (transaction.Status != PaymentStatus.Pending)
            {
                return new PaymentProcessResult { Outcome = PaymentOutcome.AlreadyProcessed, Transaction = transaction };
            }

            // VNPAY tính tiền theo đơn vị x100
            if (paidAmountX100 != transaction.Amount * 100L)
            {
                return new PaymentProcessResult { Outcome = PaymentOutcome.AmountMismatch, Transaction = transaction };
            }

            var newStatus = paymentSucceeded ? PaymentStatus.Success : PaymentStatus.Failed;
            var now = DateTime.Now;
            DateTime? paidAt = paymentSucceeded ? now : null;

            // Cập nhật trạng thái và giao gói/đơn hàng phải cùng thành công hoặc cùng bị hủy.
            // Nếu có lỗi trước CommitAsync, mọi thay đổi được rollback và giao dịch vẫn là Pending
            await using var dbTransaction = await _context.Database.BeginTransactionAsync();

            // Giành quyền xử lý bằng một câu lệnh cập nhật có điều kiện: nếu trang quay về và IPN
            // cùng đến một lúc thì chỉ một bên được xử lý
            int claimed = await _context.PaymentTransactions
                .Where(t => t.Id == transaction.Id && t.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Status, newStatus)
                    .SetProperty(t => t.PaidAt, paidAt)
                    .SetProperty(t => t.VnPayTransactionNo, vnPayTransactionNo));

            if (claimed == 0)
            {
                return new PaymentProcessResult { Outcome = PaymentOutcome.AlreadyProcessed, Transaction = transaction };
            }

            transaction.Status = newStatus;
            transaction.PaidAt = paidAt;
            transaction.VnPayTransactionNo = vnPayTransactionNo;

            if (!paymentSucceeded)
            {
                if (transaction.PaymentType == PaymentType.Subscription && transaction.SubscriptionId.HasValue)
                {
                    await _subscriptionService.MarkFailedAsync(transaction.SubscriptionId.Value);
                }

                await dbTransaction.CommitAsync();
                return new PaymentProcessResult { Outcome = PaymentOutcome.Failed, Transaction = transaction };
            }

            if (transaction.PaymentType == PaymentType.Subscription)
            {
                if (transaction.SubscriptionId.HasValue)
                {
                    await _subscriptionService.ActivateAsync(transaction.SubscriptionId.Value);
                }
            }
            else
            {
                await CreateOrderFromTransactionAsync(transaction);
            }

            await dbTransaction.CommitAsync();
            return new PaymentProcessResult { Outcome = PaymentOutcome.Success, Transaction = transaction };
        }

        // Tạo đơn hàng đúng với danh sách phim đã ghi trong giao dịch, rồi bỏ các phim đó khỏi giỏ hàng
        private async Task CreateOrderFromTransactionAsync(PaymentTransaction transaction)
        {
            var movieIds = (transaction.ItemIds ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(int.Parse)
                .ToList();

            if (movieIds.Count == 0)
            {
                return;
            }

            var movies = await _context.Movies.Where(m => movieIds.Contains(m.Id)).ToListAsync();
            var items = movies.Select(m => new ShoppingCartItem { Movie = m, UserId = transaction.UserId }).ToList();

            var user = await _userManager.FindByIdAsync(transaction.UserId);
            await _orderService.StoreOrderAsync(items, transaction.UserId, user?.Email ?? string.Empty, DateTime.Now);

            var cartRows = await _context.ShoppingCartItems
                .Where(c => c.UserId == transaction.UserId && movieIds.Contains(c.Movie.Id))
                .ToListAsync();
            _context.ShoppingCartItems.RemoveRange(cartRows);
            await _context.SaveChangesAsync();
        }
    }
}