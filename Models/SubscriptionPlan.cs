using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Models
{
    public class SubscriptionPlan
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Plan name")]
        [Required(ErrorMessage = "Plan name is required")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Description")]
        [StringLength(500)]
        public string? Description { get; set; }

        [Display(Name = "Price (VND)")]
        [Range(10000, 100000000, ErrorMessage = "Price must be between 10,000 and 100,000,000 VND")]
        public int Price { get; set; }

        [Display(Name = "Duration (days)")]
        [Range(1, 3650, ErrorMessage = "Duration must be between 1 and 3650 days")]
        public int DurationDays { get; set; } = 30;

        [Display(Name = "Available for sale")]
        public bool IsActive { get; set; } = true;

        public List<UserSubscription> UserSubscriptions { get; set; } = new();
    }
}
