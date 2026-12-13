using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data.Services;
using MovieTicket.Data.Services.Vnpay;
using MovieTicket.Data.ViewModels;
using MovieTicket.Models.VNPay;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    [Authorize]
    public class SubscriptionController : Controller
    {
        private readonly ISubscriptionService _subscriptionService;
        private readonly IPaymentService _paymentService;
        private readonly IVnPayService _vnPayService;

        public SubscriptionController(ISubscriptionService subscriptionService, IPaymentService paymentService,
            IVnPayService vnPayService)
        {
            _subscriptionService = subscriptionService;
            _paymentService = paymentService;
            _vnPayService = vnPayService;
        }

        // Ai cũng xem được danh sách gói
        [AllowAnonymous]
        public async Task<IActionResult> Plans()
        {
            var vm = new SubscriptionPlansVM
            {
                Plans = await _subscriptionService.GetPlansAsync(true)
            };

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                vm.Info = await _subscriptionService.GetUserSubscriptionInfoAsync(userId);
            }

            return View(vm);
        }

        // Đăng ký hoặc gia hạn: tạo thuê bao chờ thanh toán, ghi giao dịch rồi chuyển sang VNPAY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Subscribe(int planId)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var subscription = await _subscriptionService.CreatePendingSubscriptionAsync(userId, planId);
            if (subscription == null)
            {
                TempData["FlashError"] = "This plan is not available.";
                return RedirectToAction(nameof(Plans));
            }

            // Số tiền luôn lấy từ gói trong cơ sở dữ liệu, không nhận từ trình duyệt
            int amount = subscription.Plan.Price;
            var transaction = await _paymentService.CreateSubscriptionTransactionAsync(userId, amount, subscription.Id);

            var model = new PaymentInformationModel
            {
                Amount = amount,
                Name = User.Identity?.Name ?? "user",
                OrderDescription = "Dang ky goi thue bao #" + subscription.Id,
                OrderType = "other",
                TxnRef = transaction.TxnRef
            };

            return Redirect(_vnPayService.CreatePaymentUrl(model, HttpContext));
        }

        public async Task<IActionResult> My()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var info = await _subscriptionService.GetUserSubscriptionInfoAsync(userId);
            return View(info);
        }
    }
}
