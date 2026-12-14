
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TuanBaoEventWeb2.Models;
using TuanBaoEventWeb2.ViewModels;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using TuanBaoEventWeb2.Services;

namespace TuanBaoEventWeb2.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "Email này đã được sử dụng.");

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                // Mọi tài khoản đăng ký công khai đều là Customer
                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    "Customer");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return View(model);
                }


                // Tạo token xác thực email bằng ASP.NET Core Identity
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

                // Mã hóa token để đưa vào URL
                var encodedToken = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(token));

                // Tạo liên kết xác thực email
                var confirmationUrl = Url.Action(
                    "ConfirmEmail",
                    "Account",
                    new
                    {
                        userId = user.Id,
                        code = encodedToken
                    },
                    protocol: Request.Scheme);

                if (string.IsNullOrEmpty(confirmationUrl))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Không thể tạo liên kết xác thực email.");

                    return View(model);
                }

                // Nội dung email
                var emailBody = $@"
<div style='font-family:Arial,sans-serif;
            max-width:600px;margin:auto;
            padding:30px;border:1px solid #eee;'>

    <h2 style='color:#003C32;'>
        TUAN BAO PALACE
    </h2>

    <h3>Xác thực địa chỉ email</h3>

    <p>Xin chào {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>

    <p>
        Cảm ơn bạn đã đăng ký tài khoản tại Tuan Bao Palace.
        Vui lòng xác thực email để kích hoạt tài khoản.
    </p>

    <a href='{confirmationUrl}'
       style='display:inline-block;
              background:#D4AF55;
              color:#003C32;
              padding:14px 24px;
              text-decoration:none;
              font-weight:bold;'>
        XÁC THỰC EMAIL
    </a>

    <p style='margin-top:25px;color:#777;'>
        Nếu bạn không đăng ký tài khoản này,
        hãy bỏ qua email.
    </p>
</div>";

                // Gửi email xác thực
                try
                {
                    await _emailService.SendEmailAsync(
                        user.Email!,
                        "Xác thực tài khoản - Tuan Bao Palace",
                        emailBody);
                }
                catch (Exception)
                {
                    TempData["EmailError"] =
                        "Tài khoản đã được tạo nhưng email xác thực chưa gửi được. Vui lòng thử lại hoặc liên hệ quản trị viên.";

                    return RedirectToAction("EmailConfirmation");
                }

                // Chuyển sang trang thông báo kiểm tra email
                return RedirectToAction("EmailConfirmation");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Email hoặc mật khẩu không chính xác.");

                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                if (await _userManager.IsInRoleAsync(user, "Staff"))
                {
                    return RedirectToAction("Index", "Staff");
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Tài khoản tạm thời bị khóa. Vui lòng thử lại sau.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Email hoặc mật khẩu không chính xác.");
            }

            return View(model);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Profile
        [Microsoft.AspNetCore.Authorization.Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                CreatedAt = user.CreatedAt
            };

            return View(model);
        }

        // POST: /Account/Profile
        [Microsoft.AspNetCore.Authorization.Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            // Email hiện chỉ hiển thị, chưa cho phép đổi tại trang này
            model.Email = user.Email ?? string.Empty;
            model.CreatedAt = user.CreatedAt;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.PhoneNumber = model.PhoneNumber.Trim();

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["SuccessMessage"] =
                    "Cập nhật hồ sơ cá nhân thành công!";

                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: /Account/ChangePassword
        [Microsoft.AspNetCore.Authorization.Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: /Account/ChangePassword
        [Microsoft.AspNetCore.Authorization.Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["SuccessMessage"] =
                    "Đổi mật khẩu thành công!";

                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: /Account/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: /Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            // Không tiết lộ email có tồn tại trong hệ thống hay không
            if (user == null || !user.IsActive)
            {
                return RedirectToAction("ForgotPasswordConfirmation");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var encodedToken = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(token));

            var callbackUrl = Url.Action(
                "ResetPassword",
                "Account",
                new
                {
                    email = user.Email,
                    token = encodedToken
                },
                protocol: Request.Scheme);

            if (string.IsNullOrEmpty(callbackUrl))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Không thể tạo liên kết đặt lại mật khẩu.");

                return View(model);
            }

            var emailBody = $@"
                <div style='font-family:Arial,sans-serif;
                            max-width:600px;margin:auto;
                            padding:30px;border:1px solid #eee;'>
                    <h2 style='color:#003C32;'>
                        TUAN BAO PALACE
                    </h2>

                    <h3>Yêu cầu đặt lại mật khẩu</h3>

                    <p>Xin chào {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>

                    <p>
                        Chúng tôi nhận được yêu cầu đặt lại mật khẩu
                        cho tài khoản của bạn.
                    </p>

                    <p>
                        Nhấn nút bên dưới để tạo mật khẩu mới:
                    </p>

                    <a href='{callbackUrl}'
                       style='display:inline-block;
                              background:#D4AF55;
                              color:#003C32;
                              padding:14px 24px;
                              text-decoration:none;
                              font-weight:bold;'>
                        ĐẶT LẠI MẬT KHẨU
                    </a>

                    <p style='margin-top:25px;color:#777;'>
                        Nếu bạn không thực hiện yêu cầu này,
                        hãy bỏ qua email.
                    </p>
                </div>";

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email!,
                    "Đặt lại mật khẩu - Tuan Bao Palace",
                    emailBody);
            }
            catch (Exception)
            {
                // Ghi lỗi phía máy chủ, không hiển thị thông tin SMTP cho khách
                ModelState.AddModelError(
                    string.Empty,
                    "Không thể gửi email lúc này. Vui lòng thử lại sau.");

                return View(model);
            }

            return RedirectToAction("ForgotPasswordConfirmation");
        }

        // GET: /Account/ForgotPasswordConfirmation
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // GET: /Account/ResetPassword
        [HttpGet]
        public IActionResult ResetPassword(
            string? email,
            string? token)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("ForgotPassword");
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // POST: /Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null || !user.IsActive)
            {
                return RedirectToAction("ResetPasswordConfirmation");
            }

            try
            {
                var decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(model.Token));

                var result = await _userManager.ResetPasswordAsync(
                    user,
                    decodedToken,
                    model.Password);

                if (result.Succeeded)
                {
                    return RedirectToAction("ResetPasswordConfirmation");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }
            }
            catch (FormatException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
            }

            return View(model);
        }

        // GET: /Account/ResetPasswordConfirmation
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // GET: /Account/EmailConfirmation
        [HttpGet]
        public IActionResult EmailConfirmation()
        {
            return View();
        }

        // GET: /Account/ConfirmEmail
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(
            string? userId,
            string? code)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(code))
            {
                ViewBag.Message =
                    "Liên kết xác thực không hợp lệ.";

                ViewBag.IsSuccess = false;

                return View("ConfirmEmail");
            }

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                ViewBag.Message =
                    "Không tìm thấy tài khoản cần xác thực.";

                ViewBag.IsSuccess = false;

                return View("ConfirmEmail");
            }

            try
            {
                var decodedCode = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(code));

                var result = await _userManager.ConfirmEmailAsync(
                    user,
                    decodedCode);

                if (result.Succeeded)
                {
                    ViewBag.Message =
                        "Xác thực email thành công! Bạn có thể đăng nhập.";

                    ViewBag.IsSuccess = true;

                    return View("ConfirmEmail");
                }

                ViewBag.Message =
                    "Liên kết xác thực không hợp lệ hoặc đã hết hạn.";

                ViewBag.IsSuccess = false;

                return View("ConfirmEmail");
            }
            catch (FormatException)
            {
                ViewBag.Message =
                    "Mã xác thực không hợp lệ.";

                ViewBag.IsSuccess = false;

                return View("ConfirmEmail");
            }
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
