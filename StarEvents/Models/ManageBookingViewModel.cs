
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class ManageBookingViewModel
    {
        public int BookingID { get; set; }
        public string BookingReference { get; set; }
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }

        public DateTime BookingDate { get; set; }

        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }

        public string BookingStatus { get; set; }
        public string PaymentStatus { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionReference { get; set; }

        public List<BookingTicketViewModel> Tickets { get; set; }
            = new List<BookingTicketViewModel>();
    }

    public class BookingTicketViewModel
    {
        public int TicketID { get; set; }
        public string TicketType { get; set; }
        public string EventName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class BookingStatisticsViewModel
    {
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int ExpiredBookings { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
