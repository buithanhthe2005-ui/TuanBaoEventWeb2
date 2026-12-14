
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TuanBaoEventWeb2.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;
    }
}
