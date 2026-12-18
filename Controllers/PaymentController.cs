using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data;
using MovieTicket.Data.Cart;
using MovieTicket.Data.Enums;
using MovieTicket.Data.Services;
using MovieTicket.Data.Services.Vnpay;
using MovieTicket.Models.VNPay;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly IVnPayService _vnPayService;
        private readonly IPaymentService _paymentService;
        private readonly IOrderService _ordersService;
        private readonly ShoppingCart _shoppingCart;

        public PaymentController(IVnPayService vnPayService, IPaymentService paymentService,
            IOrderService orderService, ShoppingCart shoppingCart)
        {
            _vnPayService = vnPayService;
            _paymentService = paymentService;
            _ordersService = orderService;
            _shoppingCart = shoppingCart;
        }

        // Thanh toán giỏ hàng
        [HttpPost]
        public async Task<IActionResult> CreatePaymentUrlVnpay(PaymentInformationModel model)
        {
            var items = _shoppingCart.GetShoppingCartItems();
            if (items == null || items.Count == 0)
            {
                return RedirectToAction("ShoppingCart", "Orders");
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var now = DateTime.Now;

            // Kiểm tra lại ở server: phim còn bán, không phải phim chỉ thuê bao, chưa mua
            var purchasedMovieIds = await _ordersService.GetPurchasedMovieIdsByUserIdAsync(userId);
            var problems = items.Where(i => !MovieAccess.CanBuy(i.Movie, now) || purchasedMovieIds.Contains(i.Movie.Id)).ToList();
            if (problems.Count > 0)
            {
                // Tự bỏ các phim không còn mua được khỏi giỏ để khách thanh toán lại phần còn lại
                foreach (var problem in problems)
                {
                    _shoppingCart.RemoveItemFromCart(problem.Movie);
                }
                TempData["FlashError"] = "These movies can no longer be purchased and were removed from your cart: "
                    + string.Join(", ", problems.Select(p => "\"" + p.Movie.Name + "\"")) + ".";
                return RedirectToAction("ShoppingCart", "Orders");
            }

            // Số tiền luôn được tính ở server từ giỏ hàng, không tin giá trị gửi lên từ form
            int amount = (int)_shoppingCart.GetShoppingCartTotal();
            if (amount <= 0)
            {
                return RedirectToAction("ShoppingCart", "Orders");
            }

            var transaction = await _paymentService.CreateOrderTransactionAsync(userId, amount, items.Select(i => i.Movie.Id));

            model.Amount = amount;
            model.TxnRef = transaction.TxnRef;
            model.Name = User.Identity?.Name ?? "user";
            model.OrderDescription = "Thanh toan don hang #" + transaction.TxnRef;
            model.OrderType = "other";

            return Redirect(_vnPayService.CreatePaymentUrl(model, HttpContext));
        }

        // Địa chỉ VNPAY chuyển trình duyệt của khách về sau khi thanh toán (dùng cho cả giỏ hàng và thuê bao)
        [HttpGet]
        public async Task<IActionResult> PaymentCallbackVnpay()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!TryReadVnPayResult(out var response, out long paidAmountX100))
            {
                // Không tin dữ liệu trả về, chỉ dùng mã giao dịch để biết đưa khách về đâu (và chỉ với giao dịch của chính khách)
                var type = await _paymentService.GetPaymentTypeAsync(Request.Query["vnp_TxnRef"].ToString(), userId);
                return BackAfterFailure(type, "The payment response could not be verified.");
            }

            bool paid = response.VnPayResponseCode == "00";

            var result = await _paymentService.ProcessResultAsync(response.OrderId, paid, paidAmountX100, response.TransactionId, userId);

            if (result.Outcome == PaymentOutcome.Success ||
                (result.Outcome == PaymentOutcome.AlreadyProcessed && result.Transaction?.Status == PaymentStatus.Success))
            {
                return RedirectAfterSuccess(result.Transaction.PaymentType);
            }

            var message = result.Outcome switch
            {
                PaymentOutcome.Failed => "Payment was not completed. VNPAY code: " + response.VnPayResponseCode,
                PaymentOutcome.AlreadyProcessed => "This payment was already processed and was not successful.",
                PaymentOutcome.AmountMismatch => "The paid amount does not match the order, so nothing was created.",
                PaymentOutcome.WrongUser => "This payment belongs to another account.",
                _ => "The payment could not be verified."
            };

            // Giao dịch của người khác hoặc không tồn tại: không tiết lộ, chỉ báo lỗi
            PaymentType? failedType = result.Outcome is PaymentOutcome.WrongUser or PaymentOutcome.NotFound
                ? null
                : result.Transaction?.PaymentType;
            return BackAfterFailure(failedType, message);
        }

        // Đưa khách về giỏ hàng (mua phim) hoặc trang các gói (thuê bao) kèm thông báo lỗi
        private IActionResult BackAfterFailure(PaymentType? type, string message)
        {
            if (type == null)
            {
                ViewBag.Message = message;
                return View("PaymentFailed");
            }

            TempData["FlashError"] = message;
            return type == PaymentType.Subscription
                ? RedirectToAction("Plans", "Subscription")
                : RedirectToAction("ShoppingCart", "Orders");
        }

        // Địa chỉ IPN: VNPAY gọi thẳng vào máy chủ để báo kết quả. Cấu hình địa chỉ này trên trang quản lý của VNPAY
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> VnPayIpn()
        {
            if (!TryReadVnPayResult(out var response, out long paidAmountX100))
            {
                return IpnReply("97", "Invalid signature or request");
            }

            bool paid = response.VnPayResponseCode == "00";
            PaymentProcessResult result;
            try
            {
                result = await _paymentService.ProcessResultAsync(response.OrderId, paid, paidAmountX100, response.TransactionId, null);
            }
            catch (Exception)
            {
                // Giao dịch đã được rollback; mã 99 để VNPAY gửi lại IPN
                return IpnReply("99", "Unknown error");
            }

            return result.Outcome switch
            {
                PaymentOutcome.NotFound => IpnReply("01", "Order not found"),
                PaymentOutcome.AmountMismatch => IpnReply("04", "Invalid amount"),
                PaymentOutcome.AlreadyProcessed => IpnReply("02", "Order already confirmed"),
                _ => IpnReply("00", "Confirm Success")
            };
        }

        private bool TryReadVnPayResult(out PaymentResponseModel response, out long paidAmountX100)
        {
            response = null;
            paidAmountX100 = 0;

            try
            {
                response = _vnPayService.PaymentExecute(Request.Query);
            }
            catch (Exception)
            {
                return false;
            }

            if (response == null || !response.Success)
            {
                return false;
            }

            return long.TryParse(Request.Query["vnp_Amount"].ToString(), out paidAmountX100);
        }

        private IActionResult RedirectAfterSuccess(PaymentType type)
        {
            if (type == PaymentType.Subscription)
            {
                TempData["Flash"] = "Your subscription is now active.";
                return RedirectToAction("My", "Subscription");
            }

            return RedirectToAction("OrderCompleted", "Orders");
        }

        // VNPAY yêu cầu đúng tên trường RspCode và Message (phân biệt hoa thường)
        private ContentResult IpnReply(string code, string message)
        {
            return Content("{\"RspCode\":\"" + code + "\",\"Message\":\"" + message + "\"}", "application/json");
        }
    }
}