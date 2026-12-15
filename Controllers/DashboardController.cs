using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data.Services;
using MovieTicket.Data.Static;
using MovieTicket.Data.ViewModels;

namespace MovieTicket.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class DashboardController : Controller
    {
        private readonly IDashboardService _service;
        public DashboardController(IDashboardService service)
        {
            _service = service;
        }
        public IActionResult Index()
        {
            Double currentTotalRevenue = _service.GetTotalRevenue(DateTime.Now.Month, DateTime.Now.Year).Result;
            Double previousTotalRevenue = _service.GetTotalRevenue(DateTime.Now.AddMonths(-1).Month, DateTime.Now.AddMonths(-1).Year).Result;
            Double growthRate = previousTotalRevenue == 0 ? 0 : ((currentTotalRevenue - previousTotalRevenue) / previousTotalRevenue) * 100;
            DashboardVM dashboardVM = new DashboardVM()
            {
                totalRevenue = currentTotalRevenue,
                growthRate = growthRate,
                topMovie = _service.GetTopMovie(DateTime.Now.Month, DateTime.Now.Year).Result,
                topMovies = _service.GetTopMovies(DateTime.Now.Month, DateTime.Now.Year, 10).Result,
                revenueOverTime = _service.GetMonthlyRevenue(DateTime.Now.Year).Result,
                subscriptionRevenue = _service.GetSubscriptionRevenue(DateTime.Now.Month, DateTime.Now.Year).Result,
                activeSubscriptions = _service.GetActiveSubscriptionCount().Result
            };
            return View(dashboardVM);
        }

        [HttpGet]
        public async Task<IActionResult> GetTopMovies(int month, int year, int topN)
        {
            var topMovies = await _service.GetTopMovies(month, year, topN);
            return Json(topMovies);
        }

        [HttpGet]
        public async Task<IActionResult> GetMonthlyRevenue(int year)
        {
            var revenueData = await _service.GetMonthlyRevenue(year);
            return Json(revenueData);
        }
    }
}
