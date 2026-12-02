using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MovieTicket.Data.Base;
using System.ComponentModel.DataAnnotations;

namespace MovieTicket.Models
{
    public class Actor:IEntityBase
    {
        [Key]
        public int Id { get; set; }
        [Display(Name="Profile Picture")]
        [Required(ErrorMessage ="Profile Picture URL is required")]
        public string ProfilePictureURL { get; set; }
        [Display(Name = "Full Name")]
        [Required(ErrorMessage = "Full Name is required")]
        public string FullName { get; set; }
        [Display(Name = "Biography")]
        [Required(ErrorMessage = "Biography is required")]
        [StringLength(1600,MinimumLength = 0, ErrorMessage = "Biography must be less than 1500 characters")]
        public string Bio { get; set; }

        //Relationships
        [BindNever]
        [ValidateNever]
        public List<Actor_Movie> Actors_Movies { get; set; }
    }
}
