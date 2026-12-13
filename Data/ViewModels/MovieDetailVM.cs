using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels
{
    public class MovieDetailVM
    {
        public Movie movie { get; set; }
        public string AverageRatingDisplay { get; set; }
        public int? UserRatingValue { get; set; }
        public bool IsPurchased { get; set; }
        public bool HasSubscriptionAccess { get; set; }
    }
}
