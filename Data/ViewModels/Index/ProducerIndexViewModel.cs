using MovieTicket.Models;

namespace MovieTicket.Data.ViewModels.Index
{
    public class ProducerIndexViewModel
    {
        public IEnumerable<Producer> Producers { get; set; }
        public PagingInfo PagingInfo { get; set; }
    }
}
