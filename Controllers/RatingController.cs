using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data;
using MovieTicket.Data.Services;

namespace MovieTicket.Controllers
{
    [Authorize]
    public class RatingController : Controller
    {
        public readonly IRatingService _ratingService;

        public RatingController(IRatingService ratingService)
        {
            _ratingService = ratingService;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddOrUpdateRating(int movieId, int ratingValue)
        {
            string currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            try
            {
                await _ratingService.AddOrUpdateRating(movieId, currentUserId, ratingValue);
                return Ok(new { success = true});
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Đã xảy ra lỗi khi lưu đánh giá. Vui lòng thử lại." });
            }
        }
    }
}
