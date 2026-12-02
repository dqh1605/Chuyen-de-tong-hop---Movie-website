using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieTicket.Data;
using MovieTicket.Data.Services;
using MovieTicket.Data.Static;
using MovieTicket.Data.ViewModels;
using MovieTicket.Data.ViewModels.Index;
using MovieTicket.Models;

namespace MovieTicket.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class ProducerController : Controller
    {
        private readonly IProducerService _service;

        public ProducerController(IProducerService service)
        {
            _service = service;
        }

        // async để xử lý bất đồng bộ, cho các ứng dụng có lượng truy cập cao
        // luồng sẽ không bị chặn khi chờ truy xuất CSDL
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
        {
            var data = await _service.GetAllAsync();
            int count = data.Count();
            data = data.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            var viewModel = new ProducerIndexViewModel
            {
                Producers = data,
                PagingInfo = new PagingInfo
                {
                    CurrentPage = page,
                    ItemsPerPage = pageSize,
                    TotalItems = count
                }
            };
            return View(viewModel);
        }

        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create([Bind("FullName, ProfilePictureURL, Bio")] Producer producer)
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
                return View(producer);
            }
            await _service.AddAsync(producer);
            return RedirectToAction(nameof(Index));
        }

        //Get: Rroducers/Details/Id
        [AllowAnonymous] // trang chi tiết được liên kết từ trang phim nên mọi người đều xem được
        public async Task<IActionResult> Detail(int id)
        {
            var producerDetails = await _service.GetByIdAsync(id);
            if (producerDetails == null) return View("NotFound");
            return View(producerDetails);
        }

        public async Task<IActionResult> Edit(int id)
        {

            var producerDetails = await _service.GetByIdAsync(id);
            if (producerDetails == null) return View("NotFound");
            return View(producerDetails);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id, FullName, ProfilePictureURL, Bio")] Producer producer)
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
                return View(producer);
            }
            await _service.UpdateAsync(id, producer);
            return RedirectToAction(nameof(Index));
        }

        //Get: Rroducers/Delete/Id
        public async Task<IActionResult> Delete(int id)
        {

            var producerDetails = await _service.GetByIdAsync(id);
            if (producerDetails == null) return View("NotFound");
            return View(producerDetails);
        }
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var producerDetails = await _service.GetByIdAsync(id);
            if (producerDetails == null) return View("NotFound");

            await _service.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
