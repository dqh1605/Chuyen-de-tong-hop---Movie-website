using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels
{
    public class MovieRevenueVM
    {
        public Movie movie { get; set; }
        public double totalRevenue { get; set; }
    }
}
