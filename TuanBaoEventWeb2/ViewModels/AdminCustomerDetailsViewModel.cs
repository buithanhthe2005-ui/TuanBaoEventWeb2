
using System;
using System.Collections.Generic;

namespace TuanBaoEventWeb2.ViewModels
{
    public class AdminCustomerDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }

        public int TotalBookings { get; set; }

        public List<AdminCustomerBookingItemViewModel> Bookings { get; set; }
            = new();
    }

    public class AdminCustomerBookingItemViewModel
    {
        public int BookingId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public DateTime BookingDate { get; set; }
        public int NumberOfGuests { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
