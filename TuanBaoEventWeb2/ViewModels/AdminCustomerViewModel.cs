
using System;
using System.Collections.Generic;

namespace TuanBaoEventWeb2.ViewModels
{
    public class AdminCustomerViewModel
    {
        public string Search { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public int TotalCustomers { get; set; }

        public int ActiveCustomers { get; set; }

        public int InactiveCustomers { get; set; }

        public List<AdminCustomerItemViewModel> Customers { get; set; } = new();
    }

    public class AdminCustomerItemViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public bool IsActive { get; set; }

        public int BookingCount { get; set; }
    }
}
