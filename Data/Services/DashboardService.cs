using Microsoft.EntityFrameworkCore;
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
            
            return totalRevenue;
        }
    }
}
