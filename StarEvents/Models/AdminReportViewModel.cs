
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class AdminReportViewModel
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int PendingBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int ExpiredBookings { get; set; }

        public int TotalPayments { get; set; }
        public int SuccessfulPayments { get; set; }
        public int PendingPayments { get; set; }
        public int FailedPayments { get; set; }
        public int RefundedPayments { get; set; }

        public decimal TotalRevenue { get; set; }

        public List<EventPerformanceViewModel> EventPerformance
        {
            get;
            set;
        }

        public AdminReportViewModel()
        {
            EventPerformance =
                new List<EventPerformanceViewModel>();
        }
    }

    public class EventPerformanceViewModel
    {
        public int EventID { get; set; }
        public string EventName { get; set; }
        public int TotalBookings { get; set; }
        public int TicketsSold { get; set; }
        public decimal TicketSales { get; set; }
    }
}
