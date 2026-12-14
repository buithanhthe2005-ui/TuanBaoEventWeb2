using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Services;
using System.Net;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminBookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public AdminBookingController(
            ApplicationDbContext context,
            IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // Danh sách đăng ký và chức năng tìm kiếm, lọc
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status)
        {
            var bookings = _context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                bookings = bookings.Where(b =>
                    b.FullName.Contains(search) ||
                    b.Phone.Contains(search) ||
                    b.Email.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                bookings = bookings.Where(b => b.Status == status);
            }

            ViewBag.Search = search;
            ViewBag.Status = status;

            var result = await bookings
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(result);
        }

        // Xác nhận đăng ký và gửi email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status == "Chờ duyệt")
            {
                booking.Status = "Đã xác nhận";

                // Lưu trạng thái trước khi gửi email
                await _context.SaveChangesAsync();

                try
                {
                    string subject =
                        "Xác nhận đăng ký sự kiện - TUAN BAO PALACE";

                    string htmlMessage = BuildBookingEmail(
                        booking,
                        "ĐÃ XÁC NHẬN",
                        "Chúc mừng! Đăng ký tham gia sự kiện của bạn đã được xác nhận thành công.",
                        "#14594B");

                    await _emailService.SendEmailAsync(
                        booking.Email,
                        subject,
                        htmlMessage);

                    TempData["Success"] =
                        "Đã xác nhận đăng ký và gửi email thông báo cho khách hàng!";
                }
                catch
                {
                    TempData["Success"] =
                        "Đã xác nhận đăng ký thành công, nhưng gửi email thất bại. Vui lòng kiểm tra cấu hình Gmail.";
                }
            }
            else
            {
                TempData["Error"] =
                    "Chỉ có thể xác nhận đăng ký đang ở trạng thái Chờ duyệt.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Hủy đăng ký và gửi email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status != "Đã hủy")
            {
                booking.Status = "Đã hủy";

                // Lưu trạng thái trước khi gửi email
                await _context.SaveChangesAsync();

                try
                {
                    string subject =
                        "Thông báo hủy đăng ký sự kiện - TUAN BAO PALACE";

                    string htmlMessage = BuildBookingEmail(
                        booking,
                        "ĐÃ HỦY",
                        "Rất tiếc, đăng ký tham gia sự kiện của bạn đã được hủy bởi bộ phận quản lý.",
                        "#B42318");

                    await _emailService.SendEmailAsync(
                        booking.Email,
                        subject,
                        htmlMessage);

                    TempData["Success"] =
                        "Đã hủy đăng ký và gửi email thông báo cho khách hàng!";
                }
                catch
                {
                    TempData["Success"] =
                        "Đã hủy đăng ký thành công, nhưng gửi email thất bại. Vui lòng kiểm tra cấu hình Gmail.";
                }
            }
            else
            {
                TempData["Error"] =
                    "Đăng ký này đã được hủy trước đó.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Tạo nội dung email HTML
        // Tạo nội dung email HTML chuyên nghiệp
        private string BuildBookingEmail(
            Models.Booking booking,
            string status,
            string message,
            string statusColor)
        {
            string customerName =
                System.Net.WebUtility.HtmlEncode(booking.FullName);

            string eventName =
                System.Net.WebUtility.HtmlEncode(
                    booking.Event?.Name ?? "Sự kiện Tuấn Bảo Palace");

            string location =
                System.Net.WebUtility.HtmlEncode(
                    booking.Event?.Location ?? "Chưa có thông tin");

            string eventDate = booking.Event != null
                ? booking.Event.EventDate.ToString("dd/MM/yyyy HH:mm")
                : "Chưa có thông tin";

            string bookingDate =
                booking.BookingDate.ToString("dd/MM/yyyy HH:mm");

            string numberOfGuests =
                booking.NumberOfGuests.ToString();

            return $@"
<!DOCTYPE html>
<html lang='vi'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>Thông báo đăng ký sự kiện</title>
</head>

<body style='margin:0;padding:25px;background-color:#F7F5EF;
             font-family:Arial,sans-serif;color:#252B29;'>

    <div style='max-width:620px;margin:auto;background:#FFFFFF;
                border-radius:12px;overflow:hidden;
                box-shadow:0 4px 15px rgba(0,0,0,0.08);'>

        <div style='background:#003C32;padding:30px;text-align:center;'>
            <h1 style='margin:0;color:#D4AF55;font-size:27px;'>
                TUAN BAO PALACE
            </h1>

            <p style='margin:10px 0 0;color:#FFFFFF;font-size:12px;
                      letter-spacing:2px;'>
                EVENT MANAGEMENT SYSTEM
            </p>
        </div>

        <div style='padding:30px;'>

            <h2 style='color:#003C32;margin-top:0;'>
                Xin chào {customerName}!
            </h2>

            <p style='font-size:15px;line-height:1.8;'>
                {message}
            </p>

            <div style='text-align:center;margin:25px 0;'>
                <span style='display:inline-block;
                             padding:12px 25px;
                             background:{statusColor};
                             color:#FFFFFF;
                             border-radius:6px;
                             font-weight:bold;
                             letter-spacing:1px;'>
                    {status}
                </span>
            </div>

            <h3 style='color:#003C32;
                       border-bottom:2px solid #D4AF55;
                       padding-bottom:10px;'>
                THÔNG TIN ĐĂNG KÝ
            </h3>

            <table style='width:100%;border-collapse:collapse;
                          font-size:14px;'>

                <tr>
                    <td style='padding:12px 5px;border-bottom:1px solid #EEEEEE;'>
                        Mã đăng ký
                    </td>
                    <td style='padding:12px 5px;text-align:right;
                               font-weight:bold;'>
                        #{booking.Id}
                    </td>
                </tr>

                <tr>
                    <td style='padding:12px 5px;border-bottom:1px solid #EEEEEE;'>
                        Sự kiện
                    </td>
                    <td style='padding:12px 5px;text-align:right;'>
                        {eventName}
                    </td>
                </tr>

                <tr>
                    <td style='padding:12px 5px;border-bottom:1px solid #EEEEEE;'>
                        Địa điểm
                    </td>
                    <td style='padding:12px 5px;text-align:right;'>
                        {location}
                    </td>
                </tr>

                <tr>
                    <td style='padding:12px 5px;border-bottom:1px solid #EEEEEE;'>
                        Thời gian sự kiện
                    </td>
                    <td style='padding:12px 5px;text-align:right;'>
                        {eventDate}
                    </td>
                </tr>

                <tr>
                    <td style='padding:12px 5px;border-bottom:1px solid #EEEEEE;'>
                        Số lượng khách
                    </td>
                    <td style='padding:12px 5px;text-align:right;'>
                        {numberOfGuests} người
                    </td>
                </tr>

                <tr>
                    <td style='padding:12px 5px;'>
                        Ngày đăng ký
                    </td>
                    <td style='padding:12px 5px;text-align:right;'>
                        {bookingDate}
                    </td>
                </tr>

            </table>

            <p style='margin-top:25px;font-size:14px;line-height:1.8;'>
                Cảm ơn bạn đã tin tưởng và sử dụng dịch vụ
                của TUAN BAO PALACE.
            </p>

            <p style='margin-top:25px;line-height:1.8;'>
                Trân trọng,<br>
                <strong style='color:#003C32;'>
                    TUAN BAO PALACE
                </strong>
            </p>

        </div>

        <div style='background:#003C32;padding:18px;text-align:center;'>
            <p style='margin:0;color:#D4AF55;font-size:12px;'>
                Đây là email tự động từ hệ thống quản lý sự kiện
                TUAN BAO PALACE.
            </p>
        </div>

    </div>

</body>
</html>";
        }
    }
}