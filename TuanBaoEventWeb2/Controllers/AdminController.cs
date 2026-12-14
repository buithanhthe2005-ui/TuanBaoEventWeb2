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
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin/Index

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customers = await _userManager.GetUsersInRoleAsync("Customer");

            // Xác định khoảng thời gian 6 tháng gần nhất
            var currentMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var startMonth = currentMonth.AddMonths(-5);
            var endMonth = currentMonth.AddMonths(1);

            // Lấy ngày đăng ký từ SQL Server
            var bookingDates = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.BookingDate >= startMonth && b.BookingDate < endMonth)
                .Select(b => b.BookingDate)
                .ToListAsync();

            // Tạo danh sách 6 tháng, kể cả tháng không có đăng ký
            var monthlyLabels = new List<string>();
            var monthlyCounts = new List<int>();

            for (int i = 0; i < 6; i++)
            {
                var month = startMonth.AddMonths(i);

                int count = bookingDates.Count(date =>
                    date.Year == month.Year &&
                    date.Month == month.Month);

                monthlyLabels.Add(month.ToString("MM/yyyy"));
                monthlyCounts.Add(count);
            }
            // Lấy Top 5 sự kiện có nhiều lượt đăng ký nhất
            var topEvents = await _context.Bookings
                .AsNoTracking()
                .GroupBy(b => new
                {
                    b.EventId,
                    EventName = b.Event != null
                        ? b.Event.Name
                        : "Sự kiện không xác định"
                })
                .Select(group => new TopEventStatViewModel
                {
                    EventName = group.Key.EventName,
                    BookingCount = group.Count()
                })
                .OrderByDescending(x => x.BookingCount)
                .ThenBy(x => x.EventName)
                .Take(5)
                .ToListAsync();
            // Tính doanh thu dự kiến từ các lượt đăng ký đã xác nhận
            var confirmedRevenue = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.Status == "Đã xác nhận")
                .Join(
                    _context.Events,
                    booking => booking.EventId,
                    ev => ev.Id,
                    (booking, ev) => (decimal?)(ev.Price * booking.NumberOfGuests)
                )
                .SumAsync() ?? 0m;
            // Thống kê doanh thu dự kiến theo tháng trong 6 tháng gần nhất
            var monthlyRevenueData = await _context.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.Status == "Đã xác nhận" &&
                    b.BookingDate >= startMonth &&
                    b.BookingDate < endMonth)
                .Join(
                    _context.Events,
                    booking => booking.EventId,
                    ev => ev.Id,
                    (booking, ev) => new
                    {
                        Booking = booking,
                        Event = ev
                    })
                .GroupBy(x => new
                {
                    x.Booking.BookingDate.Year,
                    x.Booking.BookingDate.Month
                })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Revenue = group.Sum(x =>
                        x.Event.Price * x.Booking.NumberOfGuests)
                })
                .ToListAsync();

            // Chuyển kết quả truy vấn thành Dictionary để tra cứu theo năm và tháng
            var revenueDictionary = monthlyRevenueData.ToDictionary(
                x => (x.Year, x.Month),
                x => x.Revenue
            );

            // Tạo đủ 6 tháng, kể cả tháng không có doanh thu
            var monthlyRevenueLabels = new List<string>();
            var monthlyRevenueAmounts = new List<decimal>();

            for (int i = 0; i < 6; i++)
            {
                var month = startMonth.AddMonths(i);

                monthlyRevenueLabels.Add(month.ToString("MM/yyyy"));

                revenueDictionary.TryGetValue(
                    (month.Year, month.Month),
                    out var revenue
                );

                monthlyRevenueAmounts.Add(revenue);
            }
            var model = new AdminDashboardViewModel
            {
                TotalEvents = await _context.Events.CountAsync(),
                TotalBookings = await _context.Bookings.CountAsync(),
                PendingBookings = await _context.Bookings.CountAsync(b => b.Status == "Chờ duyệt"),
                ConfirmedBookings = await _context.Bookings.CountAsync(b => b.Status == "Đã xác nhận"),
                CancelledBookings = await _context.Bookings.CountAsync(b => b.Status == "Đã hủy"),
                TotalCustomers = customers.Count,
                TotalMenus = await _context.Menus.CountAsync(),

                RecentBookings = await _context.Bookings
                    .AsNoTracking()
                    .Include(b => b.Event)
                    .OrderByDescending(b => b.BookingDate)
                    .Take(5)
                    .ToListAsync(),

                MonthlyBookingLabels = monthlyLabels,
                MonthlyBookingCounts = monthlyCounts,
                TopEvents = topEvents,
                ConfirmedRevenue = confirmedRevenue,
                MonthlyRevenueLabels = monthlyRevenueLabels,
                MonthlyRevenueAmounts = monthlyRevenueAmounts,
            };
            return View(model);
        }
    }
}