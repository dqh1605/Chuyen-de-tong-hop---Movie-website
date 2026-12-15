using Microsoft.EntityFrameworkCore;
using MovieTicket.Data.Enums;
using MovieTicket.Data.ViewModels;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public class DashboardService : IDashboardService
    {
        public readonly AppDBContext _context;
        public DashboardService(AppDBContext context)
        {
            _context = context;
        }
        public async Task<List<Double>> GetMonthlyRevenue(int year)
        {
            var revenueList = await _context.Orders
                .Where(o => o.OrderTime.Year == year)
                .SelectMany(o => o.OrderItems)
                .GroupBy(oi => oi.Order.OrderTime.Month)
                .Select(g => new
                {
                    Month = g.Key,
                    TotalRevenue = g.Sum(oi => oi.Price)
                })
                .ToListAsync();

            var monthlyRevenueArray = new double[12];
            foreach (var item in revenueList)
            {
                if (item.Month >= 1 && item.Month <= 12)
                {
                    monthlyRevenueArray[item.Month - 1] = item.TotalRevenue;
                }
            }
            // Cộng thêm doanh thu thuê bao (đã thanh toán thành công) theo tháng
            var subscriptionRevenue = await _context.PaymentTransactions
                .Where(t => t.PaymentType == PaymentType.Subscription
                            && t.Status == PaymentStatus.Success
                            && t.PaidAt != null
                            && t.PaidAt.Value.Year == year)
                .GroupBy(t => t.PaidAt.Value.Month)
                .Select(g => new { Month = g.Key, Total = g.Sum(t => t.Amount) })
                .ToListAsync();

            foreach (var item in subscriptionRevenue)
            {
                if (item.Month >= 1 && item.Month <= 12)
                {
                    monthlyRevenueArray[item.Month - 1] += item.Total;
                }
            }

            return monthlyRevenueArray.ToList();

        }

        public async Task<Movie> GetTopMovie(int month, int year)
        {
            var topMovieId = await _context.Orders
                .Where(o => o.OrderTime.Year == year && o.OrderTime.Month == month)
                .SelectMany(o => o.OrderItems)
                .GroupBy(m => m.MovieId)
                .Select(g => new
                {
                    MovieId = g.Key,
                    TotalRevenue = g.Sum(oi => oi.Price)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Select(x => x.MovieId)
                .FirstOrDefaultAsync();
            Movie topMovie = await _context.Movies.FirstOrDefaultAsync(m => m.Id == topMovieId);
            return topMovie;
        }

        public async Task<IEnumerable<MovieRevenueVM>> GetTopMovies(int month, int year, int topN)
        {
            var topNMoviesId = await _context.Orders
                .Where(o => o.OrderTime.Year == year && o.OrderTime.Month == month)
                .SelectMany(o => o.OrderItems)
                .GroupBy(m => m.MovieId)
                .Select(g => new
                {
                    MovieId = g.Key,
                    TotalRevenue = g.Sum(oi => oi.Price)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Take(topN)
                .ToListAsync();
            var topMovieIds = topNMoviesId.Select(x => x.MovieId).ToList();

            if (topNMoviesId.Count == 0)
            {
                return new List<MovieRevenueVM>();
            }
            var topMovies = await _context.Movies
                    .Where(m => topMovieIds.Contains(m.Id))
                    .ToListAsync();

            var topNMovies = topNMoviesId
                    .OrderByDescending(x => x.TotalRevenue)
                    .Select(revenueItem => new MovieRevenueVM
                    {
                        movie = topMovies.FirstOrDefault(m => m.Id == revenueItem.MovieId),
                        totalRevenue = revenueItem.TotalRevenue
                    })
                    .ToList();
            return topNMovies;
        }

        public async Task<Double> GetTotalRevenue(int month, int year)
        {
            var totalRevenue = await _context.Orders
                .Where(o => o.OrderTime.Year == year && o.OrderTime.Month == month)
                .SelectMany(o => o.OrderItems)
                .SumAsync(oi => oi.Price);
            
            return totalRevenue + await GetSubscriptionRevenue(month, year);
        }

        // Doanh thu thuê bao trong tháng (chỉ tính giao dịch đã thanh toán thành công)
        public async Task<Double> GetSubscriptionRevenue(int month, int year)
        {
            int total = await _context.PaymentTransactions
                .Where(t => t.PaymentType == PaymentType.Subscription
                            && t.Status == PaymentStatus.Success
                            && t.PaidAt != null
                            && t.PaidAt.Value.Year == year
                            && t.PaidAt.Value.Month == month)
                .SumAsync(t => t.Amount);

            return total;
        }

        // Số người dùng đang có thuê bao còn hạn
        public async Task<int> GetActiveSubscriptionCount()
        {
            var now = DateTime.Now;
            return await _context.UserSubscriptions
                .Where(s => s.Status == SubscriptionStatus.Active && s.StartDate <= now && s.EndDate >= now)
                .Select(s => s.UserId)
                .Distinct()
                .CountAsync();
        }
    }
}
