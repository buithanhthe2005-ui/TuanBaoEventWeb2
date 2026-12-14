
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminEventController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminEventController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // DANH SÁCH, TÌM KIẾM VÀ LỌC SỰ KIỆN
        public async Task<IActionResult> Index(
            string? search,
            string? category)
        {
            var events = _context.Events.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                events = events.Where(e =>
                    e.Name.Contains(search) ||
                    e.Location.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                events = events.Where(e => e.Category == category);
            }

            ViewBag.Search = search;
            ViewBag.Category = category;

            ViewBag.Categories = await _context.Events
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var result = await events
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return View(result);
        }

        // HIỂN THỊ FORM THÊM SỰ KIỆN
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // XỬ LÝ THÊM SỰ KIỆN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Event model,
            IFormFile? ImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (ImageFile != null)
            {
                var imageUrl = await SaveImageAsync(ImageFile);

                if (imageUrl == null)
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Ảnh không hợp lệ. Vui lòng chọn ảnh JPG, JPEG, PNG hoặc WEBP, tối đa 5MB.");

                    return View(model);
                }

                model.ImageUrl = imageUrl;
            }

            model.CreatedAt = DateTime.Now;

            _context.Events.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Thêm sự kiện thành công!";

            return RedirectToAction(nameof(Index));
        }

        // HIỂN THỊ FORM CHỈNH SỬA
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
            {
                return NotFound();
            }

            return View(eventItem);
        }

        // XỬ LÝ CHỈNH SỬA
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Event model,
            IFormFile? ImageFile)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
            {
                return NotFound();
            }

            eventItem.Name = model.Name;
            eventItem.Category = model.Category;
            eventItem.Description = model.Description;
            eventItem.Location = model.Location;
            eventItem.EventDate = model.EventDate;
            eventItem.MaxGuests = model.MaxGuests;
            eventItem.Price = model.Price;
            eventItem.IsFeatured = model.IsFeatured;

            if (ImageFile != null)
            {
                var newImageUrl = await SaveImageAsync(ImageFile);

                if (newImageUrl == null)
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Ảnh không hợp lệ. Vui lòng chọn ảnh JPG, JPEG, PNG hoặc WEBP, tối đa 5MB.");

                    return View(model);
                }

                DeleteImage(eventItem.ImageUrl);
                eventItem.ImageUrl = newImageUrl;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cập nhật sự kiện thành công!";

            return RedirectToAction(nameof(Index));
        }

        // XÓA SỰ KIỆN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
            {
                return NotFound();
            }

            DeleteImage(eventItem.ImageUrl);

            _context.Events.Remove(eventItem);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Xóa sự kiện thành công!";

            return RedirectToAction(nameof(Index));
        }

        // LƯU ẢNH VÀO WWWROOT/IMAGES/EVENTS
        private async Task<string?> SaveImageAsync(IFormFile imageFile)
        {
            if (imageFile.Length <= 0 || imageFile.Length > 5 * 1024 * 1024)
            {
                return null;
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return null;
            }

            var folderPath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "events");

            Directory.CreateDirectory(folderPath);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return $"/images/events/{fileName}";
        }

        // XÓA ẢNH CŨ KHI THAY ẢNH HOẶC XÓA SỰ KIỆN
        private void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return;
            }

            var fileName = Path.GetFileName(imageUrl);

            if (string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            var imagePath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "events",
                fileName);

            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
        }
    }
}
