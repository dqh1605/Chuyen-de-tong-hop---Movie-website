using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Data.Enums
{
    public enum MovieAccessType
    {
        [Display(Name = "Buy only")]
        PayPerView = 0,

        [Display(Name = "Subscription only")]
        Subscription = 1,

        [Display(Name = "Buy or subscription")]
        Both = 2
    }
}
