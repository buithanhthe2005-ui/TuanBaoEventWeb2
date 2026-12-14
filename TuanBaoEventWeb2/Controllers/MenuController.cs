
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;

namespace TuanBaoEventWeb2.Controllers
{
    public class MenuController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MenuController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? search,
            string? category)
        {
            // Chỉ lấy món ăn còn phục vụ
            var menus = _context.Menus
                .AsNoTracking()
                .Where(m => m.IsAvailable);

            // Tìm kiếm theo tên, loại món hoặc mô tả
            if (!string.IsNullOrWhiteSpace(search))
            {
                menus = menus.Where(m =>
                    m.Name.Contains(search) ||
                    (m.Category != null &&
                     m.Category.Contains(search)) ||
                    (m.Description != null &&
                     m.Description.Contains(search)));
            }

            // Lọc theo danh mục
            if (!string.IsNullOrWhiteSpace(category))
            {
                menus = menus.Where(m =>
                    m.Category == category);
            }

            // Lấy danh sách danh mục đang có món phục vụ
            ViewBag.Categories = await _context.Menus
                .AsNoTracking()
                .Where(m => m.IsAvailable &&
                            m.Category != null &&
                            m.Category != "")
                .Select(m => m.Category!)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.SelectedCategory = category;

            // Ưu tiên món nổi bật
            var result = await menus
                .OrderByDescending(m => m.IsFeatured)
                .ThenBy(m => m.Name)
                .ToListAsync();

            return View(result);
        }
    }
}
