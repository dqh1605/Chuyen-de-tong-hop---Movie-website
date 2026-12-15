using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels
{
    public class DashboardVM
    {
        public Double totalRevenue { get; set; }
        public double growthRate { get; set; }
        public Movie topMovie { get; set; }
        public IEnumerable<MovieRevenueVM> topMovies { get; set; }
        public List<Double> revenueOverTime { get; set; }
        public double subscriptionRevenue { get; set; }
        public int activeSubscriptions { get; set; }
    }
}
