
using System.ComponentModel.DataAnnotations;

namespace TuanBaoEventWeb2.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Địa chỉ email")]
        public string Email { get; set; } = string.Empty;
    }
}
