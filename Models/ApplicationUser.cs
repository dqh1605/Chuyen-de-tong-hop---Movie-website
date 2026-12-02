using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
        public ICollection<ShoppingCartItem> shoppingCartItems { get; set; } = new List<ShoppingCartItem>();
        public ICollection<Orders> Orders { get; set; } = new List<Orders>();
    }
}
