using MovieTicket.Data.Enums;
using MovieTicket.Models;

namespace MovieTicket.Data
{
    // Các quy tắc "phim nào được mua, phim nào xem được bằng thuê bao" dùng chung cho controller và view
    public static class MovieAccess
    {
        // Phim thuộc gói thuê bao (chỉ thuê bao hoặc cả hai)
        public static bool IsInPlan(Movie movie) => movie.AccessType != MovieAccessType.PayPerView;

        // Mua lẻ được: không phải phim chỉ thuê bao và chưa quá ngày kết thúc
        public static bool CanBuy(Movie movie, DateTime now) =>
            movie.AccessType != MovieAccessType.Subscription && now <= movie.EndDate;

        // Xem được bằng thuê bao còn hạn: phim thuộc gói và đang trong khoảng StartDate - EndDate
        public static bool IsWatchableBySubscription(Movie movie, DateTime now) =>
            IsInPlan(movie) && now >= movie.StartDate && now <= movie.EndDate;
    }
}
