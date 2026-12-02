using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels.Index
{
    public class OrderIndexViewModel
    {
        public IEnumerable<Orders> Orders { get; set; }
        public PagingInfo PagingInfo { get; set; }
    }
}
