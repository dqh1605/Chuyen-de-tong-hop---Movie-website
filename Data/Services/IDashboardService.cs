using MovieTicket.Data.ViewModels;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public interface IDashboardService
    {
        Task<Double> GetTotalRevenue(int month, int year);
        Task<Movie> GetTopMovie(int month, int year);
        Task<IEnumerable<MovieRevenueVM>> GetTopMovies(int month, int year, int topN);
        Task<List<Double>> GetMonthlyRevenue(int year);
        Task<Double> GetSubscriptionRevenue(int month, int year);
        Task<int> GetActiveSubscriptionCount();
    }
}
