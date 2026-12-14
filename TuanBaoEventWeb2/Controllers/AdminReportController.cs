using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuanBaoEventWeb2.Data;
using TuanBaoEventWeb2.Models;
using TuanBaoEventWeb2.ViewModels;
using System.Globalization;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TuanBaoEventWeb2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminReportController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? startDate,
            DateTime? endDate,
            string? status,
            int? eventId)
        {
            // Mặc định: từ đầu tháng đến hôm nay
            var today = DateTime.Today;

            var fromDate = (startDate ?? new DateTime(
                today.Year, today.Month, 1)).Date;

            var toDate = (endDate ?? today).Date;

            // Các trạng thái hợp lệ
            var validStatuses = new[]
            {
                "Chờ duyệt",
                "Đã xác nhận",
                "Đã hủy"
            };

            var selectedStatus = validStatuses.Contains(status)
                ? status!
                : "";

            // Lấy danh sách sự kiện từ SQL Server
            var availableEvents = await _context.Events
                .AsNoTracking()
                .OrderBy(e => e.Name)
                .ToListAsync();

            var model = new AdminReportViewModel
            {
                StartDate = fromDate,
                EndDate = toDate,
                SelectedStatus = selectedStatus,
                SelectedEventId = eventId,
                AvailableEvents = availableEvents,
                GeneratedAt = DateTime.Now
            };

            // Kiểm tra khoảng ngày
            if (fromDate > toDate)
            {
                model.ErrorMessage =
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc.";

                return View(model);
            }

            // Truy vấn đăng ký theo khoảng ngày
            var bookings = _context.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.BookingDate >= fromDate &&
                    b.BookingDate < toDate.AddDays(1));

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(selectedStatus))
            {
                bookings = bookings.Where(
                    b => b.Status == selectedStatus);
            }

            // Lọc theo sự kiện
            if (eventId.HasValue)
            {
                bookings = bookings.Where(
                    b => b.EventId == eventId.Value);
            }

            // Tổng số đăng ký
            model.TotalBookings = await bookings.CountAsync();

            // Đăng ký chờ duyệt
            model.PendingBookings = await bookings
                .CountAsync(b => b.Status == "Chờ duyệt");

            // Đăng ký đã xác nhận
            model.ConfirmedBookings = await bookings
                .CountAsync(b => b.Status == "Đã xác nhận");

            // Đăng ký đã hủy
            model.CancelledBookings = await bookings
                .CountAsync(b => b.Status == "Đã hủy");

            // Doanh thu từ đăng ký đã xác nhận
            model.ConfirmedRevenue = await bookings
                .Where(b => b.Status == "Đã xác nhận")
                .Join(
                    _context.Events.AsNoTracking(),
                    booking => booking.EventId,
                    ev => ev.Id,
                    (booking, ev) =>
                        (decimal?)(ev.Price * booking.NumberOfGuests)
                )
                .SumAsync() ?? 0m;

            // Các số liệu toàn hệ thống
            var customers = await _userManager
                .GetUsersInRoleAsync("Customer");

            model.TotalCustomers = customers.Count;

            model.TotalEvents = await _context.Events.CountAsync();

            model.TotalMenus = await _context.Menus.CountAsync();
            // ==========================================
            // THỐNG KÊ DOANH THU THEO TỪNG THÁNG
            // ==========================================

            // Chỉ lấy các đơn đã xác nhận.
            // Truy vấn vẫn sử dụng các bộ lọc ngày,
            // trạng thái và sự kiện đã áp dụng ở phía trên.
            var revenueRecords = await bookings
                .Where(b => b.Status == "Đã xác nhận")
                .Select(b => new
                {
                    b.BookingDate,
                    Revenue = b.Event!.Price * b.NumberOfGuests
                })
                .ToListAsync();

            // Gom doanh thu theo năm và tháng đặt sự kiện.
            var revenueByMonth = revenueRecords
                .GroupBy(x => new
                {
                    x.BookingDate.Year,
                    x.BookingDate.Month
                })
                .ToDictionary(
                    g => (g.Key.Year, g.Key.Month),
                    g => g.Sum(x => x.Revenue)
                );

            // Tạo danh sách tháng từ tháng bắt đầu
            // đến tháng kết thúc của báo cáo.
            model.RevenueChartLabels.Clear();
            model.RevenueChartAmounts.Clear();

            var currentMonth = new DateTime(
                fromDate.Year,
                fromDate.Month,
                1
            );

            var lastMonth = new DateTime(
                toDate.Year,
                toDate.Month,
                1
            );

            while (currentMonth <= lastMonth)
            {
                var key = (
                    currentMonth.Year,
                    currentMonth.Month
                );

                model.RevenueChartLabels.Add(
                    currentMonth.ToString(
                        "MM/yyyy",
                        CultureInfo.GetCultureInfo("vi-VN")
                    )
                );

                model.RevenueChartAmounts.Add(
                    revenueByMonth.TryGetValue(key, out var amount)
                        ? amount
                        : 0m
                );

                currentMonth = currentMonth.AddMonths(1);
            }

            return View(model);
        }
        // ==========================================
        // XUẤT DANH SÁCH ĐĂNG KÝ SỰ KIỆN RA EXCEL
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ExportBookings(
            DateTime? startDate,
            DateTime? endDate,
            string? status,
            int? eventId)
        {
            // Mặc định: từ ngày đầu tháng hiện tại đến hôm nay.
            var today = DateTime.Today;

            var fromDate = startDate ??
                new DateTime(today.Year, today.Month, 1);

            var toDate = endDate ?? today;

            // Kiểm tra khoảng thời gian.
            if (fromDate > toDate)
            {
                return BadRequest(
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc."
                );
            }

            // Lấy danh sách đăng ký và thông tin sự kiện.
            var bookings = _context.Bookings
                .Include(b => b.Event)
                .AsNoTracking()
                .Where(b =>
                    b.BookingDate >= fromDate &&
                    b.BookingDate < toDate.AddDays(1)
                );

            // Lọc theo trạng thái.
            var validStatuses = new[]
            {
        "Chờ duyệt",
        "Đã xác nhận",
        "Đã hủy"
    };

            if (!string.IsNullOrWhiteSpace(status) &&
                validStatuses.Contains(status))
            {
                bookings = bookings.Where(b => b.Status == status);
            }

            // Lọc theo sự kiện.
            if (eventId.HasValue)
            {
                bookings = bookings.Where(
                    b => b.EventId == eventId.Value
                );
            }

            // Sắp xếp danh sách.
            var bookingList = await bookings
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // Tạo file Excel.
            using var workbook = new XLWorkbook();

            var worksheet = workbook.Worksheets.Add(
                "Danh sách đăng ký"
            );

            // Tiêu đề báo cáo.
            worksheet.Cell("A1").Value =
                "TUAN BAO PALACE - DANH SÁCH ĐĂNG KÝ SỰ KIỆN";

            worksheet.Range("A1:N1").Merge();

            worksheet.Cell("A1").Style.Font.Bold = true;
            worksheet.Cell("A1").Style.Font.FontSize = 16;
            worksheet.Cell("A1").Style.Font.FontColor =
                XLColor.White;

            worksheet.Cell("A1").Style.Fill.BackgroundColor =
                XLColor.FromHtml("#003C32");

            worksheet.Cell("A1").Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            worksheet.Cell("A1").Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            worksheet.Row(1).Height = 32;

            // Thông tin bộ lọc.
            worksheet.Cell("A2").Value = "Từ ngày:";
            worksheet.Cell("B2").Value = fromDate;
            worksheet.Cell("B2").Style.DateFormat.Format = "dd/MM/yyyy";

            worksheet.Cell("C2").Value = "Đến ngày:";
            worksheet.Cell("D2").Value = toDate;
            worksheet.Cell("D2").Style.DateFormat.Format = "dd/MM/yyyy";

            worksheet.Cell("E2").Value = "Trạng thái:";
            worksheet.Cell("F2").Value =
                string.IsNullOrWhiteSpace(status) ||
                !validStatuses.Contains(status)
                    ? "Tất cả"
                    : status;

            worksheet.Cell("G2").Value = "Mã sự kiện:";
            worksheet.Cell("H2").Value =
                eventId.HasValue
                    ? eventId.Value
                    : "Tất cả";

            // Tiêu đề các cột.
            string[] headers =
            {
        "STT",
        "Mã đăng ký",
        "Ngày đăng ký",
        "Họ và tên",
        "Số điện thoại",
        "Email",
        "Tên sự kiện",
        "Ngày tổ chức",
        "Địa điểm",
        "Số lượng khách",
        "Giá/khách",
        "Thành tiền dự kiến",
        "Trạng thái",
        "Ghi chú"
    };

            int headerRow = 4;

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            // Định dạng hàng tiêu đề.
            var headerRange = worksheet.Range(
                headerRow, 1, headerRow, headers.Length
            );

            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor =
                XLColor.FromHtml("#14594B");

            headerRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            headerRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            headerRange.Style.Alignment.WrapText = true;

            worksheet.Row(headerRow).Height = 32;

            // Ghi dữ liệu đăng ký.
            int row = headerRow + 1;
            int stt = 1;

            foreach (var booking in bookingList)
            {
                decimal eventPrice = booking.Event?.Price ?? 0m;

                decimal totalAmount =
                    eventPrice * booking.NumberOfGuests;

                worksheet.Cell(row, 1).Value = stt;
                worksheet.Cell(row, 2).Value = booking.Id;

                worksheet.Cell(row, 3).Value = booking.BookingDate;
                worksheet.Cell(row, 3).Style.DateFormat.Format =
                    "dd/MM/yyyy HH:mm";

                worksheet.Cell(row, 4).Value = booking.FullName;
                worksheet.Cell(row, 5).Value = booking.Phone;
                worksheet.Cell(row, 6).Value = booking.Email;

                worksheet.Cell(row, 7).Value =
                    booking.Event?.Name ?? "Không có thông tin";

                if (booking.Event != null)
                {
                    worksheet.Cell(row, 8).Value =
                        booking.Event.EventDate;

                    worksheet.Cell(row, 8).Style.DateFormat.Format =
                        "dd/MM/yyyy HH:mm";

                    worksheet.Cell(row, 9).Value =
                        booking.Event.Location;
                }

                worksheet.Cell(row, 10).Value =
                    booking.NumberOfGuests;

                worksheet.Cell(row, 11).Value = eventPrice;
                worksheet.Cell(row, 12).Value = totalAmount;

                worksheet.Cell(row, 11).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                worksheet.Cell(row, 12).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                worksheet.Cell(row, 13).Value = booking.Status;
                worksheet.Cell(row, 14).Value = booking.Note;

                row++;
                stt++;
            }

            // Định dạng dữ liệu.
            if (bookingList.Count > 0)
            {
                var dataRange = worksheet.Range(
                    headerRow + 1,
                    1,
                    row - 1,
                    headers.Length
                );

                dataRange.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;

                dataRange.Style.Border.BottomBorder =
                    XLBorderStyleValues.Hair;

                dataRange.Style.Border.BottomBorderColor =
                    XLColor.FromHtml("#E7E3D8");

                // Tô màu xen kẽ các dòng.
                for (int i = headerRow + 1; i < row; i++)
                {
                    if (i % 2 == 0)
                    {
                        worksheet.Row(i).Style.Fill.BackgroundColor =
                            XLColor.FromHtml("#F7F5EF");
                    }
                }

                // Bộ lọc trên hàng tiêu đề.
                worksheet.Range(
                    headerRow, 1, row - 1, headers.Length
                ).SetAutoFilter();

                // Tổng giá trị đăng ký.
                int totalRow = row;

                worksheet.Range(totalRow, 1, totalRow, 11).Merge();

                worksheet.Cell(totalRow, 1).Value =
                    "TỔNG GIÁ TRỊ ĐĂNG KÝ";

                worksheet.Cell(totalRow, 12).FormulaA1 =
                    $"SUM(L{headerRow + 1}:L{row - 1})";

                worksheet.Cell(totalRow, 12).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                worksheet.Range(totalRow, 1, totalRow, 12)
                    .Style.Font.Bold = true;

                worksheet.Range(totalRow, 1, totalRow, 12)
                    .Style.Fill.BackgroundColor =
                        XLColor.FromHtml("#F3E7C5");
            }
            else
            {
                worksheet.Cell(headerRow + 1, 1).Value =
                    "Không có dữ liệu đăng ký phù hợp với điều kiện lọc.";

                worksheet.Range(
                    headerRow + 1, 1, headerRow + 1, headers.Length
                ).Merge();
            }

            // Điều chỉnh độ rộng cột.
            worksheet.Column(1).Width = 7;
            worksheet.Column(2).Width = 13;
            worksheet.Column(3).Width = 21;
            worksheet.Column(4).Width = 24;
            worksheet.Column(5).Width = 17;
            worksheet.Column(6).Width = 30;
            worksheet.Column(7).Width = 28;
            worksheet.Column(8).Width = 20;
            worksheet.Column(9).Width = 28;
            worksheet.Column(10).Width = 16;
            worksheet.Column(11).Width = 18;
            worksheet.Column(12).Width = 23;
            worksheet.Column(13).Width = 17;
            worksheet.Column(14).Width = 35;

            worksheet.SheetView.FreezeRows(headerRow);

            // Xuất file Excel về trình duyệt.
            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            stream.Position = 0;

            string fileName =
                $"DanhSachDangKySuKien_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        // ==========================================
        // XUẤT BÁO CÁO DOANH THU RA EXCEL
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ExportRevenue(
            DateTime? startDate,
            DateTime? endDate,
            string? status,
            int? eventId)
        {
            // 1. Xác định khoảng thời gian báo cáo.
            var today = DateTime.Today;

            var fromDate = startDate ??
                new DateTime(today.Year, today.Month, 1);

            var toDate = endDate ?? today;

            if (fromDate > toDate)
            {
                return BadRequest(
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc."
                );
            }

            // 2. Danh sách trạng thái hợp lệ.
            var validStatuses = new[]
            {
        "Chờ duyệt",
        "Đã xác nhận",
        "Đã hủy"
    };

            // 3. Lấy dữ liệu đặt sự kiện theo khoảng thời gian.
            var query = _context.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.BookingDate >= fromDate &&
                    b.BookingDate < toDate.AddDays(1)
                );

            // 4. Áp dụng bộ lọc trạng thái.
            if (!string.IsNullOrWhiteSpace(status) &&
                validStatuses.Contains(status))
            {
                query = query.Where(b => b.Status == status);
            }

            // 5. Áp dụng bộ lọc sự kiện.
            if (eventId.HasValue)
            {
                query = query.Where(
                    b => b.EventId == eventId.Value
                );
            }

            // 6. Chỉ lấy những đơn đã xác nhận để tính doanh thu.
            var confirmedBookings = await query
                .Where(b => b.Status == "Đã xác nhận")
                .Select(b => new
                {
                    b.Id,
                    b.BookingDate,
                    b.FullName,
                    b.Phone,
                    b.Email,
                    EventName = b.Event != null
                        ? b.Event.Name
                        : "Không có thông tin",
                    EventPrice = b.Event != null
                        ? b.Event.Price
                        : 0m,
                    b.NumberOfGuests,
                    Status = b.Status
                })
                .OrderBy(b => b.BookingDate)
                .ToListAsync();

            // 7. Gom doanh thu theo tháng.
            var revenueByMonth = confirmedBookings
                .GroupBy(b => new
                {
                    b.BookingDate.Year,
                    b.BookingDate.Month
                })
                .ToDictionary(
                    g => (g.Key.Year, g.Key.Month),
                    g => g.Sum(
                        x => x.EventPrice * x.NumberOfGuests
                    )
                );

            // 8. Tạo workbook Excel.
            using var workbook = new XLWorkbook();

            // ==========================================
            // SHEET 1: DOANH THU THEO THÁNG
            // ==========================================

            var summarySheet = workbook.Worksheets.Add(
                "Doanh thu theo tháng"
            );

            summarySheet.Cell("A1").Value =
                "TUAN BAO PALACE - BÁO CÁO DOANH THU";

            summarySheet.Range("A1:D1").Merge();

            summarySheet.Cell("A1").Style.Font.Bold = true;
            summarySheet.Cell("A1").Style.Font.FontSize = 17;
            summarySheet.Cell("A1").Style.Font.FontColor =
                XLColor.White;

            summarySheet.Cell("A1").Style.Fill.BackgroundColor =
                XLColor.FromHtml("#003C32");

            summarySheet.Cell("A1").Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            summarySheet.Cell("A1").Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            summarySheet.Row(1).Height = 35;

            // Thông tin điều kiện lọc.
            summarySheet.Cell("A2").Value = "Từ ngày:";
            summarySheet.Cell("B2").Value = fromDate;
            summarySheet.Cell("B2").Style.DateFormat.Format =
                "dd/MM/yyyy";

            summarySheet.Cell("C2").Value = "Đến ngày:";
            summarySheet.Cell("D2").Value = toDate;
            summarySheet.Cell("D2").Style.DateFormat.Format =
                "dd/MM/yyyy";

            summarySheet.Cell("A3").Value = "Trạng thái:";
            summarySheet.Cell("B3").Value =
                string.IsNullOrWhiteSpace(status) ||
                !validStatuses.Contains(status)
                    ? "Tất cả"
                    : status;

            summarySheet.Cell("C3").Value = "Mã sự kiện:";
            summarySheet.Cell("D3").Value =
                eventId.HasValue
                    ? eventId.Value
                    : "Tất cả";

            // Tiêu đề bảng doanh thu.
            string[] summaryHeaders =
            {
        "STT",
        "Tháng",
        "Số đơn đã xác nhận",
        "Doanh thu dự kiến"
    };

            int headerRow = 5;

            for (int i = 0; i < summaryHeaders.Length; i++)
            {
                summarySheet.Cell(headerRow, i + 1).Value =
                    summaryHeaders[i];
            }

            var summaryHeaderRange = summarySheet.Range(
                headerRow, 1, headerRow, 4
            );

            summaryHeaderRange.Style.Font.Bold = true;
            summaryHeaderRange.Style.Font.FontColor = XLColor.White;
            summaryHeaderRange.Style.Fill.BackgroundColor =
                XLColor.FromHtml("#14594B");

            summaryHeaderRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            summaryHeaderRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            summaryHeaderRange.Style.Alignment.WrapText = true;

            summarySheet.Row(headerRow).Height = 32;

            // Tạo các dòng doanh thu từng tháng.
            var currentMonth = new DateTime(
                fromDate.Year,
                fromDate.Month,
                1
            );

            var lastMonth = new DateTime(
                toDate.Year,
                toDate.Month,
                1
            );

            int row = headerRow + 1;
            int stt = 1;

            decimal totalRevenue = 0m;

            while (currentMonth <= lastMonth)
            {
                var key = (
                    currentMonth.Year,
                    currentMonth.Month
                );

                decimal monthlyRevenue =
                    revenueByMonth.TryGetValue(key, out var amount)
                        ? amount
                        : 0m;

                int monthlyBookingCount = confirmedBookings.Count(
                    b => b.BookingDate.Year == currentMonth.Year &&
                         b.BookingDate.Month == currentMonth.Month
                );

                summarySheet.Cell(row, 1).Value = stt;

                summarySheet.Cell(row, 2).Value =
                    currentMonth.ToString(
                        "MM/yyyy",
                        CultureInfo.GetCultureInfo("vi-VN")
                    );

                summarySheet.Cell(row, 3).Value =
                    monthlyBookingCount;

                summarySheet.Cell(row, 4).Value =
                    monthlyRevenue;

                summarySheet.Cell(row, 4).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                totalRevenue += monthlyRevenue;

                row++;
                stt++;

                currentMonth = currentMonth.AddMonths(1);
            }

            // Dòng tổng doanh thu.
            summarySheet.Range(row, 1, row, 3).Merge();

            summarySheet.Cell(row, 1).Value =
                "TỔNG DOANH THU TOÀN KỲ";

            summarySheet.Cell(row, 4).Value = totalRevenue;

            summarySheet.Cell(row, 4).Style.NumberFormat.Format =
                @"#,##0 ""₫""";

            var totalRange = summarySheet.Range(row, 1, row, 4);

            totalRange.Style.Font.Bold = true;

            totalRange.Style.Fill.BackgroundColor =
                XLColor.FromHtml("#F3E7C5");

            totalRange.Style.Font.FontColor =
                XLColor.FromHtml("#003C32");

            totalRange.Style.Border.TopBorder =
                XLBorderStyleValues.Medium;

            totalRange.Style.Border.TopBorderColor =
                XLColor.FromHtml("#D4AF55");

            // Định dạng bảng tổng hợp.
            summarySheet.Column(1).Width = 10;
            summarySheet.Column(2).Width = 18;
            summarySheet.Column(3).Width = 25;
            summarySheet.Column(4).Width = 28;

            summarySheet.Range(
                headerRow, 1, row, 4
            ).Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            summarySheet.SheetView.FreezeRows(headerRow);

            // ==========================================
            // SHEET 2: CHI TIẾT DOANH THU
            // ==========================================

            var detailSheet = workbook.Worksheets.Add(
                "Chi tiết doanh thu"
            );

            detailSheet.Cell("A1").Value =
                "TUAN BAO PALACE - CHI TIẾT DOANH THU";

            detailSheet.Range("A1:J1").Merge();

            detailSheet.Cell("A1").Style.Font.Bold = true;
            detailSheet.Cell("A1").Style.Font.FontSize = 16;
            detailSheet.Cell("A1").Style.Font.FontColor =
                XLColor.White;

            detailSheet.Cell("A1").Style.Fill.BackgroundColor =
                XLColor.FromHtml("#003C32");

            detailSheet.Cell("A1").Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            detailSheet.Row(1).Height = 35;

            string[] detailHeaders =
            {
        "STT",
        "Mã đăng ký",
        "Ngày đăng ký",
        "Khách hàng",
        "Số điện thoại",
        "Email",
        "Tên sự kiện",
        "Số lượng khách",
        "Giá sự kiện",
        "Doanh thu"
    };

            int detailHeaderRow = 3;

            for (int i = 0; i < detailHeaders.Length; i++)
            {
                detailSheet.Cell(detailHeaderRow, i + 1).Value =
                    detailHeaders[i];
            }

            var detailHeaderRange = detailSheet.Range(
                detailHeaderRow, 1, detailHeaderRow, 10
            );

            detailHeaderRange.Style.Font.Bold = true;
            detailHeaderRange.Style.Font.FontColor = XLColor.White;

            detailHeaderRange.Style.Fill.BackgroundColor =
                XLColor.FromHtml("#14594B");

            detailHeaderRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            detailHeaderRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            detailHeaderRange.Style.Alignment.WrapText = true;

            detailSheet.Row(detailHeaderRow).Height = 32;

            int detailRow = detailHeaderRow + 1;
            int detailStt = 1;

            foreach (var booking in confirmedBookings)
            {
                decimal revenue =
                    booking.EventPrice * booking.NumberOfGuests;

                detailSheet.Cell(detailRow, 1).Value = detailStt;
                detailSheet.Cell(detailRow, 2).Value = booking.Id;

                detailSheet.Cell(detailRow, 3).Value =
                    booking.BookingDate;

                detailSheet.Cell(detailRow, 3).Style.DateFormat.Format =
                    "dd/MM/yyyy HH:mm";

                detailSheet.Cell(detailRow, 4).Value =
                    booking.FullName;

                detailSheet.Cell(detailRow, 5).Value =
                    booking.Phone;

                detailSheet.Cell(detailRow, 6).Value =
                    booking.Email;

                detailSheet.Cell(detailRow, 7).Value =
                    booking.EventName;

                detailSheet.Cell(detailRow, 8).Value =
                    booking.NumberOfGuests;

                detailSheet.Cell(detailRow, 9).Value =
                    booking.EventPrice;

                detailSheet.Cell(detailRow, 10).Value =
                    revenue;

                detailSheet.Cell(detailRow, 9).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                detailSheet.Cell(detailRow, 10).Style.NumberFormat.Format =
                    @"#,##0 ""₫""";

                detailRow++;
                detailStt++;
            }

            // Dòng tổng doanh thu chi tiết.
            if (confirmedBookings.Count > 0)
            {
                int detailTotalRow = detailRow;

                detailSheet.Range(
                    detailTotalRow, 1, detailTotalRow, 9
                ).Merge();

                detailSheet.Cell(detailTotalRow, 1).Value =
                    "TỔNG DOANH THU";

                detailSheet.Cell(detailTotalRow, 10).FormulaA1 =
                    $"SUM(J{detailHeaderRow + 1}:J{detailRow - 1})";

                detailSheet.Cell(detailTotalRow, 10)
                    .Style.NumberFormat.Format = @"#,##0 ""₫""";

                var detailTotalRange = detailSheet.Range(
                    detailTotalRow, 1, detailTotalRow, 10
                );

                detailTotalRange.Style.Font.Bold = true;

                detailTotalRange.Style.Fill.BackgroundColor =
                    XLColor.FromHtml("#F3E7C5");
            }
            else
            {
                detailSheet.Cell(detailRow, 1).Value =
                    "Không có đơn đăng ký đã xác nhận phù hợp với điều kiện lọc.";

                detailSheet.Range(
                    detailRow, 1, detailRow, 10
                ).Merge();
            }

            // Định dạng độ rộng cột.
            detailSheet.Column(1).Width = 8;
            detailSheet.Column(2).Width = 14;
            detailSheet.Column(3).Width = 22;
            detailSheet.Column(4).Width = 25;
            detailSheet.Column(5).Width = 18;
            detailSheet.Column(6).Width = 30;
            detailSheet.Column(7).Width = 28;
            detailSheet.Column(8).Width = 18;
            detailSheet.Column(9).Width = 20;
            detailSheet.Column(10).Width = 22;

            detailSheet.SheetView.FreezeRows(detailHeaderRow);

            if (confirmedBookings.Count > 0)
            {
                detailSheet.Range(
                    detailHeaderRow,
                    1,
                    detailRow - 1,
                    10
                ).SetAutoFilter();
            }

            // 9. Xuất file Excel.
            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            stream.Position = 0;

            string fileName =
                $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        // ==========================================
        // XUẤT BÁO CÁO THỐNG KÊ RA FILE PDF
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ExportPdf(
            DateTime? startDate,
            DateTime? endDate,
            string? status,
            int? eventId)
        {
            // 1. Xác định khoảng thời gian báo cáo.
            var today = DateTime.Today;

            var fromDate = startDate ??
                new DateTime(today.Year, today.Month, 1);

            var toDate = endDate ?? today;

            if (fromDate > toDate)
            {
                return BadRequest(
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc."
                );
            }

            // 2. Danh sách trạng thái hợp lệ.
            var validStatuses = new[]
            {
        "Chờ duyệt",
        "Đã xác nhận",
        "Đã hủy"
    };

            // 3. Truy vấn đăng ký theo khoảng thời gian.
            var query = _context.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.BookingDate >= fromDate &&
                    b.BookingDate < toDate.AddDays(1)
                );

            // 4. Lọc trạng thái.
            if (!string.IsNullOrWhiteSpace(status) &&
                validStatuses.Contains(status))
            {
                query = query.Where(b => b.Status == status);
            }

            // 5. Lọc sự kiện.
            if (eventId.HasValue)
            {
                query = query.Where(
                    b => b.EventId == eventId.Value
                );
            }

            // 6. Lấy dữ liệu cần thiết từ cơ sở dữ liệu.
            var bookingList = await query
                .Select(b => new
                {
                    b.Id,
                    b.BookingDate,
                    b.Status,
                    b.FullName,
                    b.NumberOfGuests,

                    EventName = b.Event != null
                        ? b.Event.Name
                        : "Không có thông tin",

                    EventPrice = b.Event != null
                        ? b.Event.Price
                        : 0m
                })
                .OrderBy(b => b.BookingDate)
                .ToListAsync();

            // 7. Tính các chỉ số theo bộ lọc.
            int totalBookings = bookingList.Count;

            int pendingBookings = bookingList.Count(
                b => b.Status == "Chờ duyệt"
            );

            int confirmedBookings = bookingList.Count(
                b => b.Status == "Đã xác nhận"
            );

            int cancelledBookings = bookingList.Count(
                b => b.Status == "Đã hủy"
            );

            decimal confirmedRevenue = bookingList
                .Where(b => b.Status == "Đã xác nhận")
                .Sum(b => b.EventPrice * b.NumberOfGuests);

            // 8. Thông tin tổng quan toàn hệ thống.
            int totalEvents = await _context.Events.CountAsync();

            int totalMenus = await _context.Menus.CountAsync();

            var customers = await _userManager.GetUsersInRoleAsync(
                "Customer"
            );

            int totalCustomers = customers.Count;

            // 9. Gom doanh thu đã xác nhận theo tháng.
            var revenueRecords = bookingList
                .Where(b => b.Status == "Đã xác nhận")
                .GroupBy(b => new
                {
                    b.BookingDate.Year,
                    b.BookingDate.Month
                })
                .ToDictionary(
                    g => (g.Key.Year, g.Key.Month),
                    g => new
                    {
                        Count = g.Count(),
                        Revenue = g.Sum(
                            x => x.EventPrice * x.NumberOfGuests
                        )
                    }
                );

            var monthlyReports = new List<(
                string Month,
                int Count,
                decimal Revenue
            )>();

            var currentMonth = new DateTime(
                fromDate.Year,
                fromDate.Month,
                1
            );

            var lastMonth = new DateTime(
                toDate.Year,
                toDate.Month,
                1
            );

            while (currentMonth <= lastMonth)
            {
                var key = (
                    currentMonth.Year,
                    currentMonth.Month
                );

                int count = 0;
                decimal revenue = 0m;

                if (revenueRecords.TryGetValue(key, out var item))
                {
                    count = item.Count;
                    revenue = item.Revenue;
                }

                monthlyReports.Add((
                    currentMonth.ToString("MM/yyyy"),
                    count,
                    revenue
                ));

                currentMonth = currentMonth.AddMonths(1);
            }

            // 10. Chuẩn bị thông tin bộ lọc để hiển thị.
            string statusText =
                string.IsNullOrWhiteSpace(status) ||
                !validStatuses.Contains(status)
                    ? "Tất cả trạng thái"
                    : status;

            string eventText = "Tất cả sự kiện";

            if (eventId.HasValue)
            {
                eventText = await _context.Events
                    .Where(e => e.Id == eventId.Value)
                    .Select(e => e.Name)
                    .FirstOrDefaultAsync() ?? "Sự kiện không tồn tại";
            }

            string dateRange =
                $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";

            var viCulture = CultureInfo.GetCultureInfo("vi-VN");

            // 11. Tạo tài liệu PDF.
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);

                    page.DefaultTextStyle(style =>
                        style.FontFamily("Lato").FontSize(10)
                    );

                    // HEADER
                    page.Header().Column(column =>
                    {
                        column.Item()
                            .Text("TUAN BAO PALACE")
                            .FontSize(21)
                            .Bold()
                            .FontColor(Colors.Teal.Darken4);

                        column.Item()
                            .Text("BÁO CÁO THỐNG KÊ VÀ DOANH THU")
                            .FontSize(15)
                            .Bold()
                            .FontColor(Colors.Amber.Darken2);

                        column.Item()
                            .PaddingTop(5)
                            .LineHorizontal(2)
                            .LineColor(Colors.Amber.Darken2);
                    });

                    // CONTENT
                    page.Content()
                        .PaddingVertical(15)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            // Thông tin báo cáo.
                            column.Item()
                                .Text("I. THÔNG TIN BÁO CÁO")
                                .FontSize(12)
                                .Bold()
                                .FontColor(Colors.Teal.Darken4);

                            column.Item().Text(
                                $"Ngày lập báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm}"
                            );

                            column.Item().Text(
                                $"Khoảng thời gian: {dateRange}"
                            );

                            column.Item().Text(
                                $"Trạng thái lọc: {statusText}"
                            );

                            column.Item().Text(
                                $"Sự kiện: {eventText}"
                            );

                            // Tổng quan hệ thống.
                            column.Item()
                                .PaddingTop(8)
                                .Text("II. TỔNG QUAN HỆ THỐNG")
                                .FontSize(12)
                                .Bold()
                                .FontColor(Colors.Teal.Darken4);

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                });

                                void AddSummaryRow(
                                    string label,
                                    string value)
                                {
                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(label);

                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(value)
                                        .Bold();
                                }

                                AddSummaryRow(
                                    "Tổng số sự kiện",
                                    totalEvents.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Tổng số khách hàng",
                                    totalCustomers.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Tổng số thực đơn",
                                    totalMenus.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Tổng lượt đăng ký theo bộ lọc",
                                    totalBookings.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Đơn chờ duyệt",
                                    pendingBookings.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Đơn đã xác nhận",
                                    confirmedBookings.ToString("N0", viCulture)
                                );

                                AddSummaryRow(
                                    "Đơn đã hủy",
                                    cancelledBookings.ToString("N0", viCulture)
                                );
                            });

                            // Doanh thu.
                            column.Item()
                                .PaddingTop(8)
                                .Text("III. BÁO CÁO DOANH THU")
                                .FontSize(12)
                                .Bold()
                                .FontColor(Colors.Teal.Darken4);

                            column.Item()
                                .Background(Colors.Amber.Lighten4)
                                .Border(1)
                                .BorderColor(Colors.Amber.Darken2)
                                .Padding(12)
                                .Column(revenueColumn =>
                                {
                                    revenueColumn.Item()
                                        .Text("TỔNG DOANH THU DỰ KIẾN")
                                        .FontSize(10)
                                        .Bold()
                                        .FontColor(Colors.Teal.Darken4);

                                    revenueColumn.Item()
                                        .Text(
                                            confirmedRevenue.ToString(
                                                "N0",
                                                viCulture
                                            ) + " VNĐ"
                                        )
                                        .FontSize(20)
                                        .Bold()
                                        .FontColor(Colors.Teal.Darken4);
                                });

                            // Bảng doanh thu theo tháng.
                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(35);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(3);
                                });

                                table.Header(header =>
                                {
                                    header.Cell()
                                        .Background(Colors.Teal.Darken4)
                                        .Padding(6)
                                        .Text("STT")
                                        .FontColor(Colors.White)
                                        .Bold();

                                    header.Cell()
                                        .Background(Colors.Teal.Darken4)
                                        .Padding(6)
                                        .Text("Tháng")
                                        .FontColor(Colors.White)
                                        .Bold();

                                    header.Cell()
                                        .Background(Colors.Teal.Darken4)
                                        .Padding(6)
                                        .Text("Số đơn")
                                        .FontColor(Colors.White)
                                        .Bold();

                                    header.Cell()
                                        .Background(Colors.Teal.Darken4)
                                        .Padding(6)
                                        .Text("Doanh thu")
                                        .FontColor(Colors.White)
                                        .Bold();
                                });

                                int index = 1;

                                foreach (var item in monthlyReports)
                                {
                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(index.ToString());

                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(item.Month);

                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(item.Count.ToString("N0", viCulture));

                                    table.Cell()
                                        .BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6)
                                        .Text(
                                            item.Revenue.ToString(
                                                "N0",
                                                viCulture
                                            ) + " đ"
                                        );

                                    index++;
                                }
                            });

                            // Ghi chú.
                            column.Item()
                                .PaddingTop(8)
                                .Text(
                                    "Ghi chú: Doanh thu được tính bằng giá sự kiện " +
                                    "nhân với số lượng khách của các đơn đã xác nhận. " +
                                    "Đây là doanh thu dự kiến, không phải số tiền thực thu."
                                )
                                .FontSize(9)
                                .Italic()
                                .FontColor(Colors.Grey.Darken2);
                        });

                    // FOOTER
                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span("TUAN BAO PALACE  |  Trang ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                });
            });

            // 12. Tạo dữ liệu PDF và trả về trình duyệt.
            byte[] pdfBytes = document.GeneratePdf();

            string fileName =
                $"BaoCaoThongKe_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return File(
                pdfBytes,
                "application/pdf",
                fileName
            );
        }
    }
}