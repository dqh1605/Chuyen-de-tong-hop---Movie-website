using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data;
using MovieTicket.Data.Enums;
using MovieTicket.Data.Cart;
using MovieTicket.Data.Services;
using MovieTicket.Data.ViewModels;
using MovieTicket.Data.ViewModels.Index;
using System.Globalization;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly IMovieService _movieService;
        private readonly ShoppingCart _shoppingCart;
        private readonly IOrderService _ordersService;
        private readonly ISubscriptionService _subscriptionService;

        public OrdersController(IMovieService movieService, ShoppingCart shoppingCart, IOrderService ordersService, ISubscriptionService subscriptionService)
        {
            _movieService = movieService;
            _shoppingCart = shoppingCart;
            _ordersService = ordersService;
            _subscriptionService = subscriptionService;
        }

        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            string userRole = User.FindFirstValue(ClaimTypes.Role);

            var orders = await _ordersService.GetOrdersByUserIdAndRoleAsync(userId, userRole);

            int count = orders.Count();

            orders = orders
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new OrderIndexViewModel()
            {
                Orders = orders,
                PagingInfo = new PagingInfo
                {
                    CurrentPage = page,
                    ItemsPerPage = pageSize,
                    TotalItems = count
                }
            };
            return View(viewModel);
        }

        public IActionResult ShoppingCart()
        {
            var items = _shoppingCart.GetShoppingCartItems();

            var response = new ShoppingCartVM()
            {
                shoppingCartItems = items,
                ShoppingCartTotal = _shoppingCart.GetShoppingCartTotal()
            };

            return View(response);
        }

        public async Task<IActionResult> AddItemToShoppingCart(int id)
        {
            var item = await _movieService.GetMovieByIdAsync(id);

            if (item == null)
            {
                return RedirectToAction(nameof(ShoppingCart));
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var now = DateTime.Now;

            if (item.AccessType == MovieAccessType.Subscription)
            {
                TempData["FlashError"] = "This movie is only available with a subscription.";
                return RedirectToAction("Detail", "Movie", new { id });
            }

            if (now > item.EndDate)
            {
                TempData["FlashError"] = "This movie is no longer available.";
                return RedirectToAction("Detail", "Movie", new { id });
            }

            var purchasedMovieIds = await _ordersService.GetPurchasedMovieIdsByUserIdAsync(userId);
            if (purchasedMovieIds.Contains(id))
            {
                TempData["FlashError"] = "You already own this movie.";
                return RedirectToAction("Detail", "Movie", new { id });
            }

            // Phim thuộc gói và người dùng đang có thuê bao còn hạn thì không cần mua lẻ
            if (MovieAccess.IsWatchableBySubscription(item, now) &&
                await _subscriptionService.HasActiveSubscriptionAsync(userId))
            {
                TempData["FlashError"] = "This movie is already included in your subscription.";
                return RedirectToAction("Detail", "Movie", new { id });
            }

            _shoppingCart.AddItemToCart(item);
            return RedirectToAction(nameof(ShoppingCart));
        }

        public async Task<IActionResult> RemoveItemFromShoppingCart(int id)
        {
            var movie = await _movieService.GetMovieByIdAsync(id);

            if (movie != null)
            {
                _shoppingCart.RemoveItemFromCart(movie);
            }

            var newTotal = _shoppingCart.GetShoppingCartTotal();

            var formattedTotal = newTotal.ToString("c", new CultureInfo("vi-VN"));
            return Json(new
            {
                newTotal = formattedTotal,
                rawTotal = newTotal
            });
        }

        public IActionResult OrderCompleted()
        {
            return View();
        }
    }
}
