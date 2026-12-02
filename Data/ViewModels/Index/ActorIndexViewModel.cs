using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels.Index
{
    public class ActorIndexViewModel
    {
        public IEnumerable<Actor> Actors { get; set; }
        public PagingInfo PagingInfo { get; set; }
    }
}
