
using Microsoft.EntityFrameworkCore;

namespace MovieTicket.Data.Services
{
    public class RatingService : IRatingService
    {
        public readonly AppDBContext _context;
        public RatingService(AppDBContext context)
        {
            _context = context;
        }
        public async Task AddOrUpdateRating(int movieId, string userId, int ratingValue)
        {
            var rating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.MovieId == movieId && r.UserId == userId);
            if (rating != null)
            {
                // Update existing rating
                rating.RateValue = ratingValue;
                _context.Ratings.Update(rating);
            }
            else
            {
                // Add new rating
                var newRating = new Models.Rating
                {
                    MovieId = movieId,
                    UserId = userId,
                    RateValue = ratingValue
                };
                await _context.Ratings.AddAsync(newRating);
            }
            await _context.SaveChangesAsync();
        }
        public async Task<Double> GetAverageRating(int movieId)
        {
            var averageRating = await _context.Ratings
                    .Where(r => r.MovieId == movieId)
                    .Select(r => (int)r.RateValue)
                    .ToListAsync();

            if (!averageRating.Any())
            {
                return 0.0;
            }

            return averageRating.Sum() / averageRating.Count();
        }

        public async Task<int?> GetUserRatingForMovie(int movieId, string userId)
        {
            var rating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.MovieId == movieId && r.UserId == userId);
            return rating?.RateValue;
        }

        public async Task<Dictionary<int, double>> GetRatingForMultiMovies(IEnumerable<int> movieIds)
        {
            var ratings = await _context.Ratings
                .Where(r => movieIds.Contains(r.MovieId))
                .ToListAsync();
            var ratingDict = ratings
                .GroupBy(r => r.MovieId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Average(r => (double)r.RateValue)
                );
            // Ensure all movieIds are present in the dictionary
            foreach (var movieId in movieIds)
            {
                if (!ratingDict.ContainsKey(movieId))
                {
                    ratingDict[movieId] = 0.0;
                }
            }
            return ratingDict;
        }
    }
}
