using Microsoft.AspNetCore.Mvc;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult About()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contact(ContactViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ViewBag.SuccessMessage =
                "Thông tin đã được kiểm tra hợp lệ. Chức năng lưu vào cơ sở dữ liệu và gửi email sẽ được tích hợp ở bước tiếp theo.";

            ModelState.Clear();

            return View(new ContactViewModel());
        }
    }
}