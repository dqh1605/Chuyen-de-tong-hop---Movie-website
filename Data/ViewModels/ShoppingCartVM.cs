using MovieTicket.Data.Cart;
using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels
{
    public class ShoppingCartVM
    {
        public ICollection<ShoppingCartItem> shoppingCartItems { get; set; }
        public double ShoppingCartTotal { get; set; }
    }
}
