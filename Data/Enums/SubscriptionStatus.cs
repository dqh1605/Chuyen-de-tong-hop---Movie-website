namespace MovieTicket.Data.Enums
{
    public enum SubscriptionStatus
    {
        Pending = 0,    // đã tạo, chờ thanh toán
        Active = 1,     // đã thanh toán, đang hoặc sẽ có hiệu lực theo StartDate - EndDate
        Expired = 2,    // đã quá EndDate
        Cancelled = 3   // thanh toán thất bại
    }
}
