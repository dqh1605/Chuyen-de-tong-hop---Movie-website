using MovieTicket.Data.ViewModels;
using MovieTicket.Models;
using static MovieTicket.Data.Base.IEntityBaseRepository;

namespace MovieTicket.Data.Services
{
    public interface IMovieService : IEntityBaseRepository<Movie>
    {
        Task<Movie> GetMovieByIdAsync(int id);
        Task<IEnumerable<Movie>> GetMoviesByIdsAsync(List<int> movieIds);
        Task<NewMovieDropdownsVM> GetNewMovieDropdownsValues();
        Task AddNewMovieAsync(NewMovieVM data);
        Task UpdateMovieAsync(NewMovieVM data);
    }
}
