namespace MovieTicket.Data.Services
{
    public interface IRatingService
    {
        Task AddOrUpdateRating(int movieId, string userId, int ratingValue);
        Task<Double> GetAverageRating(int movieId);
        Task<int?> GetUserRatingForMovie(int movieId, string userId);
        Task<Dictionary<int, double>> GetRatingForMultiMovies(IEnumerable<int> movieIds);
    }
}
