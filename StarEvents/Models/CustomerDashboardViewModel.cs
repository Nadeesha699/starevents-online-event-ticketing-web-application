
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerDashboardViewModel
    {
        public string CustomerName { get; set; }

        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int TotalTickets { get; set; }
        public int LoyaltyBalance { get; set; }

        public List<CustomerEventViewModel> UpcomingEvents { get; set; }
            = new List<CustomerEventViewModel>();
    }
}
