
using System.ComponentModel.DataAnnotations.Schema;

namespace TuanBaoEventWeb2.Models
{
    [Table("EventMenus")]
    public class EventMenu
    {
        public int EventId { get; set; }

        [ForeignKey(nameof(EventId))]
        public Event? Event { get; set; }

        public int MenuId { get; set; }

        [ForeignKey(nameof(MenuId))]
        public Menu? Menu { get; set; }
    }
}
