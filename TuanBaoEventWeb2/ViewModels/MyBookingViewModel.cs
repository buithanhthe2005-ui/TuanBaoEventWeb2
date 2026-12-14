
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.ViewModels
{
    public class MyBookingViewModel
    {
        public Booking Booking { get; set; } = new Booking();

        public List<Menu> Menus { get; set; } = new List<Menu>();
    }
}
