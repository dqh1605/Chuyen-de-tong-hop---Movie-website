using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data.Cart;
using MovieTicket.Data.Services;
using MovieTicket.Data.Services.Vnpay;
using MovieTicket.Models.VNPay;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        // Thời gian tối đa (phút) từ lúc tạo link thanh toán đến lúc VNPAY gọi về
        private const int CallbackWindowMinutes = 30;

        private readonly IVnPayService _vnPayService;
        private readonly IOrderService _ordersService;
        private readonly ShoppingCart _shoppingCart;
        public PaymentController(IVnPayService vnPayService, IOrderService orderService, ShoppingCart shoppingCart)
        {
            _vnPayService = vnPayService;
            _ordersService = orderService;
            _shoppingCart = shoppingCart;
        }

        [HttpPost]
        public IActionResult CreatePaymentUrlVnpay(PaymentInformationModel model)
        {
            var items = _shoppingCart.GetShoppingCartItems();
            if (items == null || items.Count == 0)
            {
                return RedirectToAction("ShoppingCart", "Orders");
            }

            // Số tiền luôn được tính lại ở server từ giỏ hàng, không tin giá trị gửi lên từ form
            model.Amount = _shoppingCart.GetShoppingCartTotal();

            var url = _vnPayService.CreatePaymentUrl(model, HttpContext);

            return Redirect(url);
        }

        [HttpGet]
        public async Task<IActionResult> PaymentCallbackVnpay()
        {
            var response = _vnPayService.PaymentExecute(Request.Query);

            if (!response.Success || response.VnPayResponseCode != "00")
            {
                ViewBag.Message = "Payment failed. VNPAY code: " + response.VnPayResponseCode;
                return View("PaymentFailed");
            }

            var items = _shoppingCart.GetShoppingCartItems();
            if (items == null || items.Count == 0)
            {
                // Giỏ hàng đã được xử lý (ví dụ tải lại trang callback): không tạo đơn lần hai
                return RedirectToAction("OrderCompleted", "Orders");
            }

            // 1) Số tiền VNPAY báo về phải đúng bằng tổng giỏ hàng hiện tại (VNPAY tính theo đơn vị x100)
            string paidText = Request.Query["vnp_Amount"].ToString();
            long expectedAmount = (long)(int)_shoppingCart.GetShoppingCartTotal() * 100;
            if (!long.TryParse(paidText, out long paidAmount) || paidAmount != expectedAmount)
            {
                ViewBag.Message = "The paid amount does not match your cart, so no order was created.";
                return View("PaymentFailed");
            }

            // 2) Link thanh toán phải còn mới (chặn dùng lại callback cũ)
            if (!IsRecentTxnRef(Request.Query["vnp_TxnRef"].ToString()))
            {
                ViewBag.Message = "This payment link has expired, so no order was created.";
                return View("PaymentFailed");
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            string userEmailAddress = User.FindFirstValue(ClaimTypes.Email);

            DateTime orderTime = DateTime.Now;
            await _ordersService.StoreOrderAsync(items, userId, userEmailAddress, orderTime);
            await _shoppingCart.ClearShoppingCartAsync();

            return RedirectToAction("OrderCompleted", "Orders");
        }

        // vnp_TxnRef được tạo từ DateTime.Now.Ticks lúc tạo link thanh toán
        private static bool IsRecentTxnRef(string txnRef)
        {
            if (!long.TryParse(txnRef, out long ticks) || ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            {
                return false;
            }

            var age = DateTime.Now - new DateTime(ticks);
            return age >= TimeSpan.FromMinutes(-1) && age <= TimeSpan.FromMinutes(CallbackWindowMinutes);
        }
    }
}
