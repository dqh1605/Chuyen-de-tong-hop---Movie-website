using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data.Cart;
using MovieTicket.Data.Services;
using MovieTicket.Data.Services.Vnpay;
using MovieTicket.Models.VNPay;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    public class PaymentController : Controller
    {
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
            var url = _vnPayService.CreatePaymentUrl(model, HttpContext);

            return Redirect(url);
        }
        [HttpGet]
        public async Task<IActionResult> PaymentCallbackVnpay()
        {
            var response = _vnPayService.PaymentExecute(Request.Query);
            if (response.Success && response.VnPayResponseCode == "00")
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                string userEmailAddress = User.FindFirstValue(ClaimTypes.Email);

                var items = _shoppingCart.GetShoppingCartItems();

                if (items != null && items.Count > 0)
                {
                    DateTime orderTime = DateTime.Now;
                    await _ordersService.StoreOrderAsync(items, userId, userEmailAddress, orderTime);
                    await _shoppingCart.ClearShoppingCartAsync();
                }
                return RedirectToAction("OrderCompleted", "Orders");
            }
            else
            {
                ViewBag.Message = "Payment failed. VNPAY code: " + response.VnPayResponseCode;
                return View("PaymentFailed");
            }
        }
    }
}
