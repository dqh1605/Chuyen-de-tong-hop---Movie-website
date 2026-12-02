using Microsoft.EntityFrameworkCore;
using MovieTicket.Models;

namespace MovieTicket.Data.Cart
{
    public class ShoppingCart
    {
        public AppDBContext _context { get; set; }
        public string _userId { get; set; }

        public ShoppingCart(AppDBContext context, string UserId)
        {
            _context = context;
            _userId = UserId;
        }

        public void AddItemToCart(Movie movie)
        {
            var shoppingCartItem = _context.ShoppingCartItems.FirstOrDefault(n => n.Movie.Id == movie.Id && n.UserId == _userId);
            if (shoppingCartItem == null)
            {
                shoppingCartItem = new ShoppingCartItem()
                {
                    Movie = movie,
                    UserId = _userId
                };
                _context.ShoppingCartItems.Add(shoppingCartItem);
            }
            _context.SaveChanges();
        }

        public void RemoveItemFromCart(Movie movie)
        {
            var shoppingCartItem = _context.ShoppingCartItems.FirstOrDefault(n => n.Movie.Id == movie.Id && n.UserId == _userId);
            if (shoppingCartItem != null)
            {
                _context.ShoppingCartItems.Remove(shoppingCartItem);
            }
            _context.SaveChanges();
        }

        public List<ShoppingCartItem> GetShoppingCartItems()
        {
            if (string.IsNullOrEmpty(_userId)) return new List<ShoppingCartItem>();

            // SỬA: Truy vấn theo UserId
            return _context.ShoppingCartItems
                .Where(n => n.UserId == _userId)
                .Include(n => n.Movie)
                .ToList();
        }

        public double GetShoppingCartTotal()
        {
            if (string.IsNullOrEmpty(_userId)) return 0;
            var total = _context.ShoppingCartItems
                .Where(n => n.UserId == _userId)
                .Select(n => n.Movie.Price)
                .Sum();
            return total;
        }

        public async Task ClearShoppingCartAsync()
        {
            if (string.IsNullOrEmpty(_userId)) return;

            var items = await _context.ShoppingCartItems
                .Where(n => n.UserId == _userId)
                .ToListAsync();

            _context.ShoppingCartItems.RemoveRange(items);
            await _context.SaveChangesAsync();
        }
    }
}
