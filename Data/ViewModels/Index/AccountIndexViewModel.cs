using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels.Index
{
    public class AccountIndexViewModel
    {
        public IEnumerable<ApplicationUser> Users { get; set; }
        public PagingInfo PagingInfo { get; set; }
    }
}
