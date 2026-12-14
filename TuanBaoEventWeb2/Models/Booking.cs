
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TuanBaoEventWeb2.Models
{
    public class Booking
    {
        public int Id { get; set; }

        // Sự kiện khách hàng đăng ký
        [Required(ErrorMessage = "Vui lòng chọn sự kiện")]
        public int EventId { get; set; }

        [ForeignKey(nameof(EventId))]
        public Event? Event { get; set; }

        // Tài khoản khách hàng đăng ký
        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }

        // Thông tin người đăng ký
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(150)]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(256)]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số lượng khách")]
        [Range(1, 10000, ErrorMessage = "Số lượng khách phải từ 1 đến 10000")]
        [Display(Name = "Số lượng khách")]
        public int NumberOfGuests { get; set; }

        [StringLength(1000)]
        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }

        // Thời điểm khách gửi đăng ký
        public DateTime BookingDate { get; set; } = DateTime.Now;

        // Trạng thái xử lý đăng ký
        [StringLength(50)]
        public string Status { get; set; } = "Chờ duyệt";
    }
}
