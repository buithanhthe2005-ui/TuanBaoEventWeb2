
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TuanBaoEventWeb2.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sự kiện.")]
        [StringLength(200)]
        [Display(Name = "Tên sự kiện")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn loại sự kiện.")]
        [StringLength(100)]
        [Display(Name = "Loại sự kiện")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mô tả.")]
        [StringLength(2000)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa điểm.")]
        [StringLength(200)]
        [Display(Name = "Địa điểm")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngày tổ chức.")]
        [Display(Name = "Ngày tổ chức")]
        public DateTime EventDate { get; set; }

        [Range(1, 10000, ErrorMessage = "Số khách phải từ 1 đến 10000.")]
        [Display(Name = "Số khách tối đa")]
        public int MaxGuests { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0", "1000000000",
            ErrorMessage = "Giá sự kiện không hợp lệ.")]
        [Display(Name = "Giá sự kiện")]
        public decimal Price { get; set; }

        [StringLength(500)]
        [Display(Name = "Đường dẫn ảnh")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Sự kiện nổi bật")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
