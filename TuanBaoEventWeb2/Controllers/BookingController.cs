
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;
using TuanBaoEventWeb2.ViewModels;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Mở biểu mẫu đăng ký sự kiện
        [HttpGet]
        public async Task<IActionResult> Create(int? eventId)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            if (!currentUser.IsActive)
            {
                return Forbid();
            }

            var model = new BookingViewModel
            {
                FullName = currentUser.FullName,
                Phone = currentUser.PhoneNumber ?? string.Empty,
                Email = currentUser.Email ?? string.Empty,
                EventId = eventId ?? 0,
                NumberOfGuests = 1
            };

            await LoadEventsAsync(model);
            if (eventId.HasValue)
            {
                await LoadEventMenusAsync(eventId.Value);
            }
            else
            {
                ViewBag.EventMenus = new List<Menu>();
            }

            return View(model);
        }


        // Lịch sử đăng ký sự kiện của khách hàng đang đăng nhập
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            // Lấy danh sách đăng ký của khách hàng hiện tại
            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Where(b => b.UserId == currentUser.Id)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // Lấy danh sách ID sự kiện đã đăng ký
            var eventIds = bookings
                .Select(b => b.EventId)
                .Distinct()
                .ToList();

            // Lấy thực đơn của những sự kiện trên
            var eventMenus = await _context.EventMenus
                .AsNoTracking()
                .Where(em =>
                    eventIds.Contains(em.EventId) &&
                    em.Menu != null &&
                    em.Menu.IsAvailable)
                .Select(em => new
                {
                    em.EventId,
                    Menu = em.Menu!
                })
                .OrderByDescending(em => em.Menu.IsFeatured)
                .ThenBy(em => em.Menu.Name)
                .ToListAsync();

            // Kết hợp thông tin Booking và thực đơn
            var model = bookings.Select(booking =>
                new MyBookingViewModel
                {
                    Booking = booking,

                    Menus = eventMenus
                        .Where(em => em.EventId == booking.EventId)
                        .Select(em => em.Menu)
                        .ToList()
                })
                .ToList();

            return View(model);
        }


        // Xem chi tiết một lượt đăng ký của khách hàng
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            if (!currentUser.IsActive)
            {
                return Forbid();
            }

            // Chỉ lấy Booking thuộc tài khoản đang đăng nhập
            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.UserId == currentUser.Id);

            // Không tìm thấy hoặc Booking không thuộc tài khoản hiện tại
            if (booking == null)
            {
                return NotFound();
            }

            // Lấy thực đơn hiện đang phục vụ của sự kiện
            var menus = await _context.EventMenus
                .AsNoTracking()
                .Where(em =>
                    em.EventId == booking.EventId &&
                    em.Menu != null &&
                    em.Menu.IsAvailable)
                .Select(em => em.Menu!)
                .OrderByDescending(m => m.IsFeatured)
                .ThenBy(m => m.Name)
                .ToListAsync();

            var model = new MyBookingViewModel
            {
                Booking = booking,
                Menus = menus
            };

            return View(model);
        }


        // Khách hàng hủy yêu cầu đăng ký sự kiện
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            if (!currentUser.IsActive)
            {
                return Forbid();
            }

            // Chỉ lấy Booking thuộc tài khoản đang đăng nhập
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.UserId == currentUser.Id);

            if (booking == null)
            {
                return NotFound();
            }

            // Chỉ cho phép hủy khi đang chờ duyệt
            if (booking.Status != "Chờ duyệt")
            {
                TempData["BookingError"] =
                    "Chỉ có thể hủy đăng ký khi đang ở trạng thái Chờ duyệt.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = booking.Id });
            }

            booking.Status = "Đã hủy";

            await _context.SaveChangesAsync();

            TempData["BookingSuccess"] =
                "Bạn đã hủy đăng ký sự kiện thành công.";

            return RedirectToAction(
                nameof(Details),
                new { id = booking.Id });
        }


        // Xử lý thông tin khách hàng gửi đăng ký
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingViewModel model)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            if (!currentUser.IsActive)
            {
                return Forbid();
            }

            // Kiểm tra sự kiện được chọn
            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == model.EventId);

            if (eventItem == null)
            {
                ModelState.AddModelError(
                    nameof(model.EventId),
                    "Sự kiện không tồn tại. Vui lòng chọn lại.");
            }
            else if (model.NumberOfGuests > eventItem.MaxGuests)
            {
                ModelState.AddModelError(
                    nameof(model.NumberOfGuests),
                    $"Số lượng khách không được vượt quá {eventItem.MaxGuests} người.");
            }

            if (!ModelState.IsValid)
            {
                await LoadEventsAsync(model);
                await LoadEventMenusAsync(model.EventId);
                return View(model);
            }

            // Tạo đăng ký từ tài khoản đang đăng nhập
            var booking = new Booking
            {
                EventId = eventItem!.Id,
                UserId = currentUser.Id,
                FullName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                Email = model.Email.Trim(),
                NumberOfGuests = model.NumberOfGuests,
                Note = model.Note?.Trim(),
                BookingDate = DateTime.Now,
                Status = "Chờ duyệt"
            };

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();

            TempData["BookingSuccess"] =
                "Đăng ký sự kiện thành công! Đăng ký của bạn đang chờ xác nhận.";

            return RedirectToAction(
                nameof(Create),
                new { eventId = eventItem.Id });
        }

        // Lấy danh sách sự kiện để hiển thị trong ô chọn
        private async Task LoadEventsAsync(BookingViewModel model)
        {
            model.Events = await _context.Events
                .AsNoTracking()
                .OrderBy(e => e.EventDate)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.Name + " - " +
                           e.EventDate.ToString("dd/MM/yyyy")
                })
                .ToListAsync();
        }
        private async Task LoadEventMenusAsync(int eventId)
        {
            var eventMenus = await _context.EventMenus
                .AsNoTracking()
                .Where(em =>
                    em.EventId == eventId &&
                    em.Menu != null &&
                    em.Menu.IsAvailable)
                .Select(em => em.Menu!)
                .OrderByDescending(m => m.IsFeatured)
                .ThenBy(m => m.Name)
                .ToListAsync();

            ViewBag.EventMenus = eventMenus;
        }
    }
}
