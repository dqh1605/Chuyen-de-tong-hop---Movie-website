using Microsoft.EntityFrameworkCore;
using MovieTicket.Data.Base;
using MovieTicket.Models;

namespace MovieTicket.Data.Services
{
    public class ActorService : EntityBaseRepository<Actor>, IActorService
    {
        public ActorService(AppDBContext context) : base(context) { }
    }
}
