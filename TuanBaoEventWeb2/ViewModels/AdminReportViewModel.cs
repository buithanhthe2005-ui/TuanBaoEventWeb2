using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.ViewModels
{
    public class AdminReportViewModel
    {
        // Khoảng thời gian lọc
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Trạng thái đăng ký
        public string SelectedStatus { get; set; } = "";

        // Sự kiện được chọn
        public int? SelectedEventId { get; set; }

        // Danh sách sự kiện hiển thị trong dropdown
        public List<Event> AvailableEvents { get; set; } = new();

        // Thông tin báo cáo
        public DateTime GeneratedAt { get; set; }

        public int TotalEvents { get; set; }
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalMenus { get; set; }

        public decimal ConfirmedRevenue { get; set; }

        // Thông báo lỗi
        public string? ErrorMessage { get; set; }
        // Dữ liệu biểu đồ doanh thu theo tháng
        public List<string> RevenueChartLabels { get; set; } = new();

        public List<decimal> RevenueChartAmounts { get; set; } = new();
    }
}