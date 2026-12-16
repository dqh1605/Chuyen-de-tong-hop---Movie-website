using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieTicket.Data;
using MovieTicket.Data.Services;
using MovieTicket.Data.Static;
using MovieTicket.Data.ViewModels;
using MovieTicket.Data.ViewModels.Index;
using MovieTicket.Models;
using System.Security.Claims;

namespace MovieTicket.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class MovieController : Controller
    {
        private readonly IMovieService _service;
        private readonly IOrderService _orderService;
        private readonly IRatingService _ratingService;
        private readonly ISubscriptionService _subscriptionService;

        public MovieController(IMovieService service, IOrderService orderService, IRatingService ratingService, ISubscriptionService subscriptionService)
        {
            _service = service;
            _orderService = orderService;
            _ratingService = ratingService;
            _subscriptionService = subscriptionService;
        }

        // async để xử lý bất đồng bộ, cho các ứng dụng có lượng truy cập cao
        // luồng sẽ không bị chặn khi chờ truy xuất CSDL
        [AllowAnonymous]
        public async Task<IActionResult> Index(int page = 1,int pageSize = 15)
        {
            string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var allMovies = await _service.GetAllAsync(); ;
            
            if (!string.IsNullOrEmpty(userId))
            {
                // ToListAsync, CountAsync là các phương thức bất đồng bộ giúp truy xuất dữ liệu từ CSDL mà không làm chặn luồng chính
                // allMovies đã được truy vấn từ trước và thành 1 list trong bộ nhớ nên không cần dùng ToListAsync nữa
                var purchasedMovieIds = await _orderService.GetPurchasedMovieIdsByUserIdAsync(userId);
                allMovies = allMovies
                    .Where(movie => !purchasedMovieIds.Contains(movie.Id))
                    .ToList();

            }

            var viewModel = await GetMovieIndexView(allMovies, page, pageSize);

            return View(viewModel);
        }
        [AllowAnonymous]
        public async Task<IActionResult> MyMovie(int page = 1, int pageSize = 15)
        {
            // [AllowAnonymous] chỉ để bỏ yêu cầu Admin của lớp, nên phải tự kiểm tra đăng nhập
            if (User.Identity?.IsAuthenticated != true)
            {
                return Challenge();
            }

            string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var purchasedMovieIds = await _orderService.GetPurchasedMovieIdsByUserIdAsync(userId);
            var allMovies = await _service.GetMoviesByIdsAsync(purchasedMovieIds);
            var viewModel = await GetMovieIndexView(allMovies, page, pageSize);
            return View("IndexMyMovie", viewModel);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Filter(string searchString, int page = 1, int pageSize = 15)
        {
            var allMovies = await _service.GetAllAsync();
            if (!string.IsNullOrEmpty(searchString))
            {
                var search = searchString.ToLower();
                allMovies = allMovies.Where(n => n.Name.ToLower().Contains(search) || n.Description.ToLower().Contains(search)).ToList();
            }

            var viewModel = await GetMovieIndexView(allMovies, page, pageSize);

            return View("Index", viewModel);
        }

        //GET: Movie/Detail/Id
        [AllowAnonymous]
        public async Task<IActionResult> Detail(int id)
        {
            var movieDetail = await _service.GetMovieByIdAsync(id);
            if (movieDetail == null)
            {
                return NotFound();
            }

            double avgRating = await _ratingService.GetAverageRating(id);
            string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int? userRating = null;
            bool isPurchased = false;
            bool hasSubscriptionAccess = false;

            if (!string.IsNullOrEmpty(userId))
            {
                var purchasedMovieIds = await _orderService.GetPurchasedMovieIdsByUserIdAsync(userId);
                isPurchased = purchasedMovieIds.Contains(id);

                // Phim thuộc gói, đang trong khoảng StartDate - EndDate và người dùng có thuê bao còn hạn
                if (MovieAccess.IsWatchableBySubscription(movieDetail, DateTime.Now))
                {
                    hasSubscriptionAccess = await _subscriptionService.HasActiveSubscriptionAsync(userId);
                }

                userRating = await _ratingService.GetUserRatingForMovie(id, userId);
            }

            var viewModel = new MovieDetailVM
            {
                movie = movieDetail,
                AverageRatingDisplay = avgRating > 0 ? avgRating.ToString("0.0") : "N/A",
                IsPurchased = isPurchased,
                HasSubscriptionAccess = hasSubscriptionAccess,
                UserRatingValue = userRating
            };
            return View(viewModel);
        }

        //GET: Movies/Create
        public async Task<IActionResult> Create()
        {
            var movieDropdownsData = await _service.GetNewMovieDropdownsValues();
            ViewBag.Producers = new SelectList(movieDropdownsData.Producers, "Id", "FullName");
            ViewBag.Actors = new SelectList(movieDropdownsData.Actors, "Id", "FullName");

            var producerDetails = movieDropdownsData.Producers.Select(p => new
            {
                id = p.Id,
                img = p.ProfilePictureURL,
                detailUrl = Url.Action("Detail", "Producer", new { id = p.Id })
            }).ToList();

            var actorDetails = movieDropdownsData.Actors.Select(a => new
            {
                id = a.Id,
                img = a.ProfilePictureURL,
                detailUrl = Url.Action("Detail", "Actor", new { id = a.Id })
            }).ToList();

            ViewBag.ProducerDetailsJson = System.Text.Json.JsonSerializer.Serialize(producerDetails);
            ViewBag.ActorDetailsJson = System.Text.Json.JsonSerializer.Serialize(actorDetails);

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(NewMovieVM movie)
        {
            if (!ModelState.IsValid)
            {
                var movieDropdownsData = await _service.GetNewMovieDropdownsValues();

                ViewBag.Producers = new SelectList(movieDropdownsData.Producers, "Id", "FullName");
                ViewBag.Actors = new SelectList(movieDropdownsData.Actors, "Id", "FullName");

                var producerDetails = movieDropdownsData.Producers.Select(p => new
                {
                    id = p.Id,
                    img = p.ProfilePictureURL,
                    detailUrl = Url.Action("Detail", "Producer", new { id = p.Id })
                }).ToList();

                var actorDetails = movieDropdownsData.Actors.Select(a => new
                {
                    id = a.Id,
                    img = a.ProfilePictureURL,
                    detailUrl = Url.Action("Detail", "Actor", new { id = a.Id })
                }).ToList();

                ViewBag.ProducerDetailsJson = System.Text.Json.JsonSerializer.Serialize(producerDetails);
                ViewBag.ActorDetailsJson = System.Text.Json.JsonSerializer.Serialize(actorDetails);

                return View(movie);
            }

            await _service.AddNewMovieAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        //GET: Movies/Edit/1
        public async Task<IActionResult> Edit(int id)
        {
            var movieDetails = await _service.GetMovieByIdAsync(id);
            if (movieDetails == null) return View("NotFound");

            var response = new NewMovieVM()
            {
                Id = movieDetails.Id,
                Name = movieDetails.Name,
                Description = movieDetails.Description,
                Price = movieDetails.Price,
                StartDate = movieDetails.StartDate,
                EndDate = movieDetails.EndDate,
                ImageURL = movieDetails.ImageURL,
                MovieCategory = movieDetails.MovieCategory,
                AccessType = movieDetails.AccessType,
                ProducerId = movieDetails.ProducerId,
                ActorIds = movieDetails.Actors_Movies.Select(n => n.ActorId).ToList(),
            };

            var movieDropdownsData = await _service.GetNewMovieDropdownsValues();

            ViewBag.Producers = new SelectList(movieDropdownsData.Producers, "Id", "FullName");
            ViewBag.Actors = new SelectList(movieDropdownsData.Actors, "Id", "FullName");

            var producerDetails = movieDropdownsData.Producers.Select(p => new {
                id = p.Id,
                name = p.FullName,
                img = p.ProfilePictureURL,
                detailUrl = $"/Producers/Details/{p.Id}"
            }).ToList();

            var actorDetails = movieDropdownsData.Actors.Select(a => new {
                id = a.Id,
                name = a.FullName,
                img = a.ProfilePictureURL,
                detailUrl = $"/Actors/Details/{a.Id}"
            }).ToList();

            ViewBag.ProducerDetailsJson = System.Text.Json.JsonSerializer.Serialize(producerDetails);
            ViewBag.ActorDetailsJson = System.Text.Json.JsonSerializer.Serialize(actorDetails);

            return View(response);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, NewMovieVM movie)
        {
            if (id != movie.Id) return View("NotFound");

            if (!ModelState.IsValid)
            {
                var movieDropdownsData = await _service.GetNewMovieDropdownsValues();

                ViewBag.Producers = new SelectList(movieDropdownsData.Producers, "Id", "FullName");
                ViewBag.Actors = new SelectList(movieDropdownsData.Actors, "Id", "FullName");

                var producerDetails = movieDropdownsData.Producers.Select(p => new
                {
                    id = p.Id,
                    img = p.ProfilePictureURL,
                    detailUrl = Url.Action("Detail", "Producer", new { id = p.Id })
                }).ToList();

                var actorDetails = movieDropdownsData.Actors.Select(a => new
                {
                    id = a.Id,
                    img = a.ProfilePictureURL,
                    detailUrl = Url.Action("Detail", "Actor", new { id = a.Id })
                }).ToList();

                ViewBag.ProducerDetailsJson = System.Text.Json.JsonSerializer.Serialize(producerDetails);
                ViewBag.ActorDetailsJson = System.Text.Json.JsonSerializer.Serialize(actorDetails);
                return View(movie);
            }

            await _service.UpdateMovieAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [AllowAnonymous] // chỉ để bỏ qua yêu cầu Admin ở cấp lớp; việc đăng nhập được kiểm tra thủ công bên dưới
        public async Task<IActionResult> StreamVideo(int id = 1)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized();
            }

            var movie = await _service.GetMovieByIdAsync(id);
            if (movie == null)
            {
                return NotFound("Movie not found");
            }

            // Chỉ Admin, người đã mua phim này, hoặc người có thuê bao còn hạn (với phim thuộc gói) mới được xem
            if (!User.IsInRole(UserRoles.Admin))
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var purchasedMovieIds = await _orderService.GetPurchasedMovieIdsByUserIdAsync(userId);
                bool allowed = purchasedMovieIds.Contains(id);

                if (!allowed && MovieAccess.IsWatchableBySubscription(movie, DateTime.Now))
                {
                    allowed = await _subscriptionService.HasActiveSubscriptionAsync(userId);
                }

                if (!allowed)
                {
                    return StatusCode(403);
                }
            }

            // Video theo mã phim: VideosStorage/{id}.mp4. Nếu chưa có file riêng thì dùng 1.mp4 (video mẫu)
            string videoFolder = Path.Combine(Directory.GetCurrentDirectory(), "VideosStorage");
            string filePath = Path.Combine(videoFolder, $"{id}.mp4");
            if (!System.IO.File.Exists(filePath))
            {
                filePath = Path.Combine(videoFolder, "1.mp4");
            }

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound($"Video file not found");
            }

            try
            {
                var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

                return new FileStreamResult(stream, "video/mp4")
                {
                    EnableRangeProcessing = true
                };
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error streaming file: {ex.Message}");
            }
        }
        private async Task<MovieIndexViewModel> GetMovieIndexView(IEnumerable<Movie> sourceMovies, int page, int pageSize)
        {
            int totalItems = sourceMovies.Count();

            var pagedMovies = sourceMovies
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var movieIdsOnPage = pagedMovies.Select(m => m.Id);

            var avgRatingsDict = await _ratingService.GetRatingForMultiMovies(movieIdsOnPage);

            var movieVMs = new List<MovieVM>();

            foreach (var movie in pagedMovies)
            {
                double avgRating = avgRatingsDict[movie.Id];

                string avgRatingDisplay = avgRating > 0 ? avgRating.ToString("0.0") : "N/A";

                movieVMs.Add(new MovieVM
                {
                    movie = movie,
                    AverageRating = avgRatingDisplay
                });
            }

            var viewModel = new MovieIndexViewModel
            {
                Movies = movieVMs,
                PagingInfo = new PagingInfo
                {
                    CurrentPage = page,
                    ItemsPerPage = pageSize,
                    TotalItems = totalItems
                }
            };

            return viewModel;
        }
    }
}
