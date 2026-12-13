using MovieTicket.Data.Base;
using MovieTicket.Data.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MovieTicket.Models
{
    public class Movie : IEntityBase
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Price { get; set; }
        public string ImageURL { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public MovieCategory MovieCategory { get; set; }

        // Mua lẻ, chỉ xem bằng thuê bao, hoặc cả hai
        public MovieAccessType AccessType { get; set; } = MovieAccessType.PayPerView;
        
        //Relationships
        public List<Actor_Movie> Actors_Movies { get; set; }
        public int ProducerId { get; set; }
        [ForeignKey("ProducerId")]
        public Producer Producer { get; set; }

        public List<Rating> Ratings { get; set; }
    }
}
