
using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace StarEvents.Models
{
    public class OrganizerSalesReportViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int EventID { get; set; }

        public List<SelectListItem> Events { get; set; }
        public List<OrganizerEventSalesItemViewModel> EventSales { get; set; }
        public List<OrganizerPaymentSummaryViewModel> PaymentSummary { get; set; }

        public int TotalBookings { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }

        public OrganizerSalesReportViewModel()
        {
            Events = new List<SelectListItem>();
            EventSales = new List<OrganizerEventSalesItemViewModel>();
            PaymentSummary = new List<OrganizerPaymentSummaryViewModel>();
        }
    }

    public class OrganizerEventSalesItemViewModel
    {
        public int EventID { get; set; }
        public string EventName { get; set; }
        public int TotalBookings { get; set; }
        public int TicketsSold { get; set; }
        public int PaidTickets { get; set; }
        public decimal Revenue { get; set; }
    }

    public class OrganizerPaymentSummaryViewModel
    {
        public string PaymentStatus { get; set; }
        public int BookingCount { get; set; }
    }
}
