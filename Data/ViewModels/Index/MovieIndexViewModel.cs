using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels.Index
{
    public class MovieIndexViewModel
    {
        public IEnumerable<MovieVM> Movies { get; set; }
        public PagingInfo PagingInfo { get; set; }
    }
}
