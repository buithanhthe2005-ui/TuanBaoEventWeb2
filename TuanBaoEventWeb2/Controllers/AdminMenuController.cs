
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminMenuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminMenuController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // DANH SÁCH THỰC ĐƠN
        public async Task<IActionResult> Index(
            string? search,
            string? category,
            string? availability)
        {
            IQueryable<Menu> query =
                _context.Menus.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(m =>
                    m.Name.Contains(search) ||
                    (m.Category != null && m.Category.Contains(search)) ||
                    (m.Description != null && m.Description.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(m => m.Category == category);
            }

            if (availability == "available")
            {
                query = query.Where(m => m.IsAvailable);
            }
            else if (availability == "unavailable")
            {
                query = query.Where(m => !m.IsAvailable);
            }

            var menus = await query
                .OrderByDescending(m => m.IsFeatured)
                .ThenByDescending(m => m.CreatedAt)
                .ToListAsync();

            ViewBag.Categories = await _context.Menus
                .AsNoTracking()
                .Where(m => m.Category != null && m.Category != "")
                .Select(m => m.Category!)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.SelectedCategory = category;
            ViewBag.Availability = availability;

            ViewBag.TotalMenus = await _context.Menus.CountAsync();
            ViewBag.AvailableMenus = await _context.Menus
                .CountAsync(m => m.IsAvailable);
            ViewBag.UnavailableMenus = await _context.Menus
                .CountAsync(m => !m.IsAvailable);
            ViewBag.FeaturedMenus = await _context.Menus
                .CountAsync(m => m.IsFeatured);

            return View(menus);
        }

        // HIỂN THỊ TRANG THÊM MÓN ĂN
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Menu());
        }

        // XỬ LÝ THÊM MÓN ĂN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Menu menu,
            IFormFile? ImageFile)
        {
            // Không cho người dùng tự nhập các trường hệ thống
            menu.Id = 0;
            menu.ImageUrl = null;
            menu.CreatedAt = DateTime.Now;
            menu.UpdatedAt = null;

            // Kiểm tra file ảnh
            if (ImageFile != null && ImageFile.Length > 0)
            {
                string extension =
                    Path.GetExtension(ImageFile.FileName).ToLowerInvariant();

                string[] allowedExtensions =
                    { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Chỉ chấp nhận ảnh JPG, JPEG, PNG hoặc WEBP.");
                }

                if (ImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Dung lượng ảnh không được vượt quá 5 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(menu);
            }

            // Lưu ảnh vào wwwroot/images/menus
            if (ImageFile != null && ImageFile.Length > 0)
            {
                menu.ImageUrl = await SaveImageAsync(ImageFile);
            }

            _context.Menus.Add(menu);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Thêm món ăn thành công!";

            return RedirectToAction(nameof(Index));
        }

        // HÀM LƯU ẢNH
        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            string extension =
                Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            string fileName =
                $"{Guid.NewGuid():N}{extension}";

            string webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");
            }

            string uploadFolder = Path.Combine(
                webRootPath,
                "images",
                "menus");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            string filePath = Path.Combine(
                uploadFolder,
                fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return "/images/menus/" + fileName;
        }

        // HIỂN THỊ TRANG CHỈNH SỬA
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var menu = await _context.Menus.FindAsync(id);

            if (menu == null)
            {
                return NotFound();
            }

            return View(menu);
        }

        // XỬ LÝ CẬP NHẬT MÓN ĂN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Menu menu,
            IFormFile? ImageFile)
        {
            if (id != menu.Id)
            {
                return BadRequest();
            }

            var existingMenu = await _context.Menus.FindAsync(id);

            if (existingMenu == null)
            {
                return NotFound();
            }

            // Kiểm tra ảnh mới nếu người dùng chọn
            if (ImageFile != null && ImageFile.Length > 0)
            {
                string extension =
                    Path.GetExtension(ImageFile.FileName).ToLowerInvariant();

                string[] allowedExtensions =
                    { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Chỉ chấp nhận ảnh JPG, JPEG, PNG hoặc WEBP.");
                }

                if (ImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "ImageFile",
                        "Dung lượng ảnh không được vượt quá 5 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                // Giữ lại ảnh hiện tại khi form có lỗi
                menu.ImageUrl = existingMenu.ImageUrl;
                return View(menu);
            }

            // Cập nhật thông tin món ăn
            existingMenu.Name = menu.Name;
            existingMenu.Category = menu.Category;
            existingMenu.Description = menu.Description;
            existingMenu.Price = menu.Price;
            existingMenu.IsAvailable = menu.IsAvailable;
            existingMenu.IsFeatured = menu.IsFeatured;
            existingMenu.UpdatedAt = DateTime.Now;

            string? oldImageUrl = existingMenu.ImageUrl;
            string? newImageUrl = null;

            // Chỉ thay ảnh khi người dùng chọn ảnh mới
            if (ImageFile != null && ImageFile.Length > 0)
            {
                newImageUrl = await SaveImageAsync(ImageFile);
                existingMenu.ImageUrl = newImageUrl;
            }

            try
            {
                await _context.SaveChangesAsync();

                // Chỉ xóa ảnh cũ sau khi cập nhật dữ liệu thành công
                if (!string.IsNullOrEmpty(newImageUrl))
                {
                    DeleteMenuImage(oldImageUrl);
                }

                TempData["SuccessMessage"] =
                    "Cập nhật món ăn thành công!";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                // Nếu lưu dữ liệu thất bại, xóa ảnh mới vừa tải lên
                if (!string.IsNullOrEmpty(newImageUrl))
                {
                    DeleteMenuImage(newImageUrl);
                }

                throw;
            }
        }

        // BẬT / TẮT TRẠNG THÁI PHỤC VỤ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAvailability(
            int id,
            string? search,
            string? category,
            string? availability)
        {
            var menu = await _context.Menus.FindAsync(id);

            if (menu == null)
            {
                TempData["ErrorMessage"] =
                    "Không tìm thấy món ăn cần cập nhật!";

                return RedirectToAction(
                    nameof(Index),
                    new { search, category, availability });
            }

            // Đảo ngược trạng thái hiện tại
            menu.IsAvailable = !menu.IsAvailable;
            menu.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = menu.IsAvailable
                ? $"Đã bật phục vụ món {menu.Name}."
                : $"Đã chuyển món {menu.Name} sang trạng thái hết món.";

            // Quay lại danh sách và giữ nguyên bộ lọc
            return RedirectToAction(
                nameof(Index),
                new { search, category, availability });
        }

        // XÓA MÓN ĂN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var menu = await _context.Menus.FindAsync(id);

            if (menu == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy món ăn cần xóa!";
                return RedirectToAction(nameof(Index));
            }

            // Lưu lại đường dẫn ảnh trước khi xóa dữ liệu
            string? imageUrl = menu.ImageUrl;

            try
            {
                // Xóa món ăn khỏi SQL Server
                _context.Menus.Remove(menu);

                await _context.SaveChangesAsync();

                // Chỉ xóa ảnh sau khi dữ liệu đã xóa thành công
                DeleteMenuImage(imageUrl);

                TempData["SuccessMessage"] =
                    "Xóa món ăn thành công!";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Không thể xóa món ăn vì dữ liệu đang được sử dụng hoặc có lỗi cơ sở dữ liệu.";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] =
                    "Đã xảy ra lỗi khi xóa món ăn. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Index));
        }


        // XÓA ẢNH CŨ DO WEBSITE QUẢN LÝ
        private void DeleteMenuImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return;
            }

            const string imagePrefix = "/images/menus/";

            if (!imageUrl.StartsWith(
                imagePrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fileName = Path.GetFileName(imageUrl);

            if (string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            string webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");
            }

            string filePath = Path.Combine(
                webRootPath,
                "images",
                "menus",
                fileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

    }
}
