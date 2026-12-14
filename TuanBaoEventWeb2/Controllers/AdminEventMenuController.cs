
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;
using TuanBaoEventWeb2.ViewModels;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminEventMenuController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminEventMenuController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách món ăn của một sự kiện
        [HttpGet]
        public async Task<IActionResult> Index(int eventId)
        {
            var eventItem = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (eventItem == null)
            {
                TempData["ErrorMessage"] =
                    "Không tìm thấy sự kiện.";

                return RedirectToAction(
                    "Index", "AdminEvent");
            }

            var selectedIds = await _context.EventMenus
                .Where(em => em.EventId == eventId)
                .Select(em => em.MenuId)
                .ToListAsync();

            var menus = await _context.Menus
                .AsNoTracking()
                .OrderByDescending(m => m.IsFeatured)
                .ThenBy(m => m.Category)
                .ThenBy(m => m.Name)
                .ToListAsync();

            var model = new EventMenuManagementViewModel
            {
                EventId = eventItem.Id,
                EventName = eventItem.Name,

                Menus = menus.Select(m =>
                    new EventMenuItemViewModel
                    {
                        Id = m.Id,
                        Name = m.Name,
                        Category = m.Category,
                        Price = m.Price,
                        ImageUrl = m.ImageUrl,
                        IsAvailable = m.IsAvailable,
                        IsFeatured = m.IsFeatured,
                        IsSelected = selectedIds.Contains(m.Id)
                    }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            int eventId,
            List<int>? selectedMenuIds)
        {
            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (eventItem == null)
            {
                TempData["ErrorMessage"] =
                    "Không tìm thấy sự kiện.";

                return RedirectToAction("Index", "AdminEvent");
            }

            selectedMenuIds ??= new List<int>();

            // Chỉ nhận các món đang phục vụ
            var validSelectedIds = await _context.Menus
                .Where(m => m.IsAvailable &&
                            selectedMenuIds.Contains(m.Id))
                .Select(m => m.Id)
                .ToListAsync();

            // Lấy tất cả liên kết hiện tại của sự kiện
            var existingLinks = await _context.EventMenus
                .Where(em => em.EventId == eventId)
                .ToListAsync();

            // Lấy ID các món hiện đang hết phục vụ
            var unavailableMenuIds = await _context.Menus
                .Where(m => !m.IsAvailable)
                .Select(m => m.Id)
                .ToListAsync();

            // Chỉ xóa liên kết món đang phục vụ
            // mà Admin đã bỏ chọn
            var linksToRemove = existingLinks
                .Where(em =>
                    !unavailableMenuIds.Contains(em.MenuId) &&
                    !validSelectedIds.Contains(em.MenuId))
                .ToList();

            _context.EventMenus.RemoveRange(linksToRemove);

            // Các liên kết đã tồn tại được giữ nguyên
            var existingMenuIds = existingLinks
                .Select(em => em.MenuId)
                .ToList();

            // Thêm những món mới được chọn
            foreach (var menuId in validSelectedIds)
            {
                if (!existingMenuIds.Contains(menuId))
                {
                    _context.EventMenus.Add(new EventMenu
                    {
                        EventId = eventId,
                        MenuId = menuId
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã cập nhật thực đơn cho sự kiện thành công!";

            return RedirectToAction(
                nameof(Index), new { eventId });
        }
    }
}
