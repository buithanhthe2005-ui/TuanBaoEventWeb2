using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.ViewModels
{
    public class AdminDashboardViewModel
    {
        // Thống kê sự kiện
        public int TotalEvents { get; set; }

        // Thống kê đăng ký
        public int TotalBookings { get; set; }

        public int PendingBookings { get; set; }

        public int ConfirmedBookings { get; set; }

        public int CancelledBookings { get; set; }

        // Thống kê khách hàng
        public int TotalCustomers { get; set; }

        // Thống kê món ăn
        public int TotalMenus { get; set; }

        // Danh sách đăng ký gần đây
        public List<Booking> RecentBookings { get; set; } = new();
        public List<string> MonthlyBookingLabels { get; set; } = new();

        public List<int> MonthlyBookingCounts { get; set; } = new();
        public List<TopEventStatViewModel> TopEvents { get; set; } = new();
        // Doanh thu dự kiến từ đăng ký đã xác nhận
        public decimal ConfirmedRevenue { get; set; }
        // Nhãn 6 tháng thống kê doanh thu
        public List<string> MonthlyRevenueLabels { get; set; } = new();

        // Doanh thu dự kiến từng tháng
        public List<decimal> MonthlyRevenueAmounts { get; set; } = new();
    }
}