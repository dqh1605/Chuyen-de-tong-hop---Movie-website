using Microsoft.EntityFrameworkCore;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDBContext _context;
        public OrderService(AppDBContext context)
        {
            _context = context;
        }
        public async Task<List<Orders>> GetOrdersByUserIdAndRoleAsync(string userId, string userRole)
        {
            var orders = await _context.Orders.Include(n => n.OrderItems).ThenInclude(n => n.Movie).Include(n => n.User).ToListAsync();

            if (userRole != "Admin")
            {
                orders = orders.Where(n => n.UserId == userId).ToList();
            }

            return orders;
        }

        // Lấy tất cả item đã mua
        public async Task<List<int>> GetPurchasedMovieIdsByUserIdAsync(string userId)
        {
            var purchasedMovieIds = await _context.Orders
                .Where(o => o.UserId == userId)
                .SelectMany(o => o.OrderItems)
                .Select(oi => oi.MovieId)
                .Distinct()
                .ToListAsync();

            return purchasedMovieIds;
        }

        public async Task StoreOrderAsync(List<ShoppingCartItem> items, string userId, string userEmailAddress, DateTime orderTime)
        {
            var order = new Orders()
            {
                UserId = userId,
                Email = userEmailAddress,
                OrderTime = orderTime
            };
            await _context.Orders.AddAsync(order);
            await _context.SaveChangesAsync();

            foreach (var item in items)
            {
                var orderItem = new OrderItem()
                {
                    MovieId = item.Movie.Id,
                    OrderId = order.Id,
                    Price = item.Movie.Price
                };
                await _context.OrderItems.AddAsync(orderItem);
            }
            await _context.SaveChangesAsync();
        }
    }
}
