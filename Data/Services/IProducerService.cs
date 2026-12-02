using MovieTicket.Data.Base;
using MovieTicket.Models;
using static MovieTicket.Data.Base.IEntityBaseRepository;

namespace MovieTicket.Data.Services
{
    public interface IProducerService : IEntityBaseRepository<Producer>
    {
    }
}
