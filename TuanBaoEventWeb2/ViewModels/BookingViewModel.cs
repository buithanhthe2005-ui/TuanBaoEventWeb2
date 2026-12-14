
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TuanBaoEventWeb2.ViewModels
{
    public class BookingViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn sự kiện")]
        [Display(Name = "Sự kiện")]
        public int EventId { get; set; }

        // Danh sách sự kiện để hiển thị trong ô chọn
        public List<SelectListItem> Events { get; set; } = new();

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
        public int NumberOfGuests { get; set; } = 1;

        [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự")]
        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }
    }
}
