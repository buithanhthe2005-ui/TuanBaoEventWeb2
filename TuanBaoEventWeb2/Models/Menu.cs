
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TuanBaoEventWeb2.Models
{
    [Table("Menus")]
    public class Menu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên món ăn")]
        [StringLength(200)]
        [Display(Name = "Tên món ăn")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Loại món ăn")]
        public string? Category { get; set; }

        [StringLength(1000)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá món ăn")]
        [Range(0, 1000000000, ErrorMessage = "Giá món ăn không hợp lệ")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Giá món ăn")]
        public decimal Price { get; set; }

        [StringLength(500)]
        [Display(Name = "Hình ảnh")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Còn phục vụ")]
        public bool IsAvailable { get; set; } = true;

        [Display(Name = "Món nổi bật")]
        public bool IsFeatured { get; set; } = false;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedAt { get; set; }
    }
}
