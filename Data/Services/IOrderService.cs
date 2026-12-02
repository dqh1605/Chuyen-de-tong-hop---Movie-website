using MovieTicket.Models;
using static MovieTicket.Data.Base.IEntityBaseRepository;

namespace MovieTicket.Data.Services
{
    public interface IOrderService
    {
        Task StoreOrderAsync(List<ShoppingCartItem> items, string userId, string userEmailAddress, DateTime orderTime);
        Task<List<Orders>> GetOrdersByUserIdAndRoleAsync(string userId, string userRole);
        Task<List<int>> GetPurchasedMovieIdsByUserIdAsync(string userId);
    }
}
