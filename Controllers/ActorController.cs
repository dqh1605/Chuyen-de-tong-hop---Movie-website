using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieTicket.Data;
using MovieTicket.Data.Services;
using MovieTicket.Data.Static;
using MovieTicket.Data.ViewModels.Index;
using MovieTicket.Models;

namespace MovieTicket.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class ActorController : Controller
    {
        private readonly IActorService _service;

        public ActorController(IActorService service)
        {
            _service = service;
        }
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
        {
            var data = await _service.GetAllAsync();

            int totalItems = data.Count();

            data = data.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var viewModel = new ActorIndexViewModel
            {
                Actors = data,
                PagingInfo = new PagingInfo
                {
                    CurrentPage = page,
                    ItemsPerPage = pageSize,
                    TotalItems = totalItems
                }
            };
            return View(viewModel);
        }
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create([Bind("FullName, ProfilePictureURL, Bio")]Actor actor)
        {
            if (!ModelState.IsValid)
            {
                // check log của lỗi
                var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                                 .Select(x => new
                                 {
                                     Field = x.Key,
                                     Errors = x.Value.Errors.Select(e => e.ErrorMessage)
                                 });
                return View(actor);
            }
            await _service.AddAsync(actor);
            return RedirectToAction(nameof(Index));
        }

        //Get: Actors/Details/Id
        [AllowAnonymous] // trang chi tiết được liên kết từ trang phim nên mọi người đều xem được
        public async Task<IActionResult> Detail(int id)
        {
            var actorDetails = await _service.GetByIdAsync(id);
            if (actorDetails == null) return View("NotFound");
            return View(actorDetails);
        }

        public async Task<IActionResult> Edit(int id)
        {

            var actorDetails = await _service.GetByIdAsync(id);
            if (actorDetails == null) return View("NotFound");
            return View(actorDetails);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id, FullName, ProfilePictureURL, Bio")] Actor actor)
        {
            if (!ModelState.IsValid)
            {
                // check log của lỗi
                var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                                 .Select(x => new
                                 {
                                     Field = x.Key,
                                     Errors = x.Value.Errors.Select(e => e.ErrorMessage)
                                 });
                return View(actor);
            }
            await _service.UpdateAsync(id, actor);
            return RedirectToAction(nameof(Index));
        }

        //Get: Actors/Delete/Id
        public async Task<IActionResult> Delete(int id)
        {

            var actorDetails = await _service.GetByIdAsync(id);
            if (actorDetails == null) return View("NotFound");
            return View(actorDetails);
        }
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var actorDetails = await _service.GetByIdAsync(id);
            if (actorDetails == null) return View("NotFound");

            await _service.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
