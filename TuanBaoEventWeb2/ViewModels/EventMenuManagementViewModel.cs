
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.ViewModels
{
    public class EventMenuManagementViewModel
    {
        public int EventId { get; set; }

        public string EventName { get; set; } = string.Empty;

        public List<EventMenuItemViewModel> Menus { get; set; }
            = new List<EventMenuItemViewModel>();
    }

    public class EventMenuItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Category { get; set; }

        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        public bool IsAvailable { get; set; }

        public bool IsFeatured { get; set; }

        public bool IsSelected { get; set; }
    }
}
