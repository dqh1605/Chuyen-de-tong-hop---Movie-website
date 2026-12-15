using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data.Services;
using MovieTicket.Data.Static;
using MovieTicket.Models;

namespace MovieTicket.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class SubscriptionPlanController : Controller
    {
        private readonly ISubscriptionService _service;

        public SubscriptionPlanController(ISubscriptionService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var plans = await _service.GetPlansAsync(false);
            return View(plans);
        }

        public IActionResult Create()
        {
            return View(new SubscriptionPlan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,Price,DurationDays,IsActive")] SubscriptionPlan plan)
        {
            if (!ModelState.IsValid)
            {
                return View(plan);
            }

            await _service.AddPlanAsync(plan);
            TempData["Flash"] = "Plan created.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var plan = await _service.GetPlanByIdAsync(id);
            if (plan == null)
            {
                return NotFound();
            }

            return View(plan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,DurationDays,IsActive")] SubscriptionPlan plan)
        {
            if (id != plan.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(plan);
            }

            bool updated = await _service.UpdatePlanAsync(plan);
            if (!updated)
            {
                return NotFound();
            }

            TempData["Flash"] = "Plan updated.";
            return RedirectToAction(nameof(Index));
        }

        // Ngừng bán: gói không còn hiện cho khách, các thuê bao đã mua vẫn giữ hiệu lực
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            bool done = await _service.DeactivatePlanAsync(id);
            if (!done)
            {
                return NotFound();
            }

            TempData["Flash"] = "Plan is no longer for sale. Existing subscriptions stay valid.";
            return RedirectToAction(nameof(Index));
        }
    }
}
