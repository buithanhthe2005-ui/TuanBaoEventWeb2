
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;
using TuanBaoEventWeb2.ViewModels;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminCustomerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminCustomerController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /AdminCustomer/Index
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            // Chỉ lấy tài khoản có vai trò Customer
            var users = await _userManager.GetUsersInRoleAsync("Customer");

            // Thống kê tổng số khách hàng
            var totalCustomers = users.Count;
            var activeCustomers = users.Count(u => u.IsActive);
            var inactiveCustomers = users.Count(u => !u.IsActive);

            // Lấy số lượt đặt sự kiện của từng khách hàng
            var userIds = users.Select(u => u.Id).ToList();

            var bookingCounts = new Dictionary<string, int>();

            if (userIds.Count > 0)
            {
                bookingCounts = await _context.Bookings
                    .Where(b => userIds.Contains(b.UserId))
                    .GroupBy(b => b.UserId)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        Count = g.Count()
                    })
                    .ToDictionaryAsync(
                        x => x.UserId,
                        x => x.Count);
            }

            // Tạo danh sách ViewModel
            var customerList = users.Select(user =>
                new AdminCustomerItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? "",
                    Phone = user.PhoneNumber ?? "",
                    CreatedAt = user.CreatedAt,
                    IsActive = user.IsActive,
                    BookingCount = bookingCounts.ContainsKey(user.Id)
                        ? bookingCounts[user.Id]
                        : 0
                }).ToList();

            // Tìm kiếm theo tên, email, số điện thoại
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                customerList = customerList
                    .Where(c =>
                        c.FullName.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase)
                        || c.Email.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase)
                        || c.Phone.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Lọc trạng thái tài khoản
            if (status == "active")
            {
                customerList = customerList
                    .Where(c => c.IsActive)
                    .ToList();
            }
            else if (status == "inactive")
            {
                customerList = customerList
                    .Where(c => !c.IsActive)
                    .ToList();
            }

            var model = new AdminCustomerViewModel
            {
                Search = search ?? "",
                Status = status ?? "",
                TotalCustomers = totalCustomers,
                ActiveCustomers = activeCustomers,
                InactiveCustomers = inactiveCustomers,
                Customers = customerList
                    .OrderByDescending(c => c.CreatedAt)
                    .ToList()
            };

            return View(model);
        }

        // GET: /AdminCustomer/Details/{id}
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            // Tìm tài khoản khách hàng
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            // Chỉ cho phép xem tài khoản có vai trò Customer
            if (!await _userManager.IsInRoleAsync(user, "Customer"))
            {
                return NotFound();
            }

            // Lấy lịch sử đặt sự kiện của khách hàng
            var bookings = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.UserId == user.Id)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            var model = new AdminCustomerDetailsViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                Phone = user.PhoneNumber ?? "",
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive,
                TotalBookings = bookings.Count,

                Bookings = bookings.Select(b =>
                    new AdminCustomerBookingItemViewModel
                    {
                        BookingId = b.Id,
                        EventName = b.Event != null
                            ? b.Event.Name
                            : "Sự kiện không còn tồn tại",
                        EventDate = b.BookingDate,
                        BookingDate = b.BookingDate,
                        NumberOfGuests = b.NumberOfGuests,
                        Status = b.Status
                    }).ToList()
            };

            return View(model);
        }

        // POST: /AdminCustomer/ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            string id,
            string? search,
            string? status)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            // Tìm tài khoản cần thay đổi trạng thái
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            // Chỉ cho phép khóa/mở khóa tài khoản Customer
            if (!await _userManager.IsInRoleAsync(user, "Customer"))
            {
                TempData["ErrorMessage"] =
                    "Không thể thay đổi trạng thái tài khoản này.";

                return RedirectToAction(nameof(Index),
                    new { search, status });
            }

            // Đảo trạng thái tài khoản
            user.IsActive = !user.IsActive;

            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                // Đổi Security Stamp để phiên đăng nhập cũ
                // được Identity nhận diện và kiểm tra lại.
                await _userManager.UpdateSecurityStampAsync(user);

                TempData["SuccessMessage"] = user.IsActive
                    ? "Đã mở khóa tài khoản khách hàng thành công!"
                    : "Đã khóa tài khoản khách hàng thành công!";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "Không thể cập nhật trạng thái tài khoản.";

                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return RedirectToAction(nameof(Index),
                new { search, status });
        }


    }
}
