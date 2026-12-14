
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Controllers
{
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EventController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Danh sách sự kiện công khai
        public async Task<IActionResult> Index(
            string? search,
            string? category)
        {
            var events = _context.Events.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                events = events.Where(e =>
                    e.Name.Contains(search) ||
                    e.Location.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                events = events.Where(e =>
                    e.Category == category);
            }

            ViewBag.Search = search;
            ViewBag.Category = category;

            ViewBag.Categories = await _context.Events
                .AsNoTracking()
                .Where(e => e.Category != null && e.Category != "")
                .Select(e => e.Category!)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var result = await events
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return View(result);
        }

        // Xem chi tiết sự kiện
        public async Task<IActionResult> Details(int id)
        {
            // Lấy thông tin sự kiện
            var eventItem = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Lấy các món ăn được gán cho sự kiện
            // Chỉ hiển thị món hiện đang phục vụ
            var eventMenus = await _context.EventMenus
                .AsNoTracking()
                .Where(em =>
                    em.EventId == id &&
                    em.Menu != null &&
                    em.Menu.IsAvailable)
                .Select(em => em.Menu!)
                .OrderByDescending(m => m.IsFeatured)
                .ThenBy(m => m.Name)
                .ToListAsync();

            // Truyền danh sách món ăn sang View
            ViewBag.EventMenus = eventMenus;

            return View(eventItem);
        }

    }
}
