using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Data.Enums
{
    public enum MovieCategory
    {
        [Display(Name = "Select Category")]
        Action = 0,
        Comedy = 1,
        Drama = 2,
        Documentary = 3,
        Horror = 4,
        Cartoon = 5
    }
}
