
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerBookingHistoryViewModel
    {
        public int BookingID { get; set; }
        public string BookingReference { get; set; }
        public DateTime BookingDate { get; set; }

        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }

        public string BookingStatus { get; set; }

        public string EventName { get; set; }
        public DateTime EventDate { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }

        public string VenueName { get; set; }
        public string Location { get; set; }

        public int TicketQuantity { get; set; }
        public int PaymentCount { get; set; }
        public string LatestPaymentStatus { get; set; }

        public bool CanCancel
        {
            get
            {
                return string.Equals(
                    BookingStatus,
                    "PENDING",
                    StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public class CustomerBookingHistoryListViewModel
    {
        public string SearchTerm { get; set; }
        public string StatusFilter { get; set; }

        public List<CustomerBookingHistoryViewModel> Bookings { get; set; }

        public CustomerBookingHistoryListViewModel()
        {
            Bookings = new List<CustomerBookingHistoryViewModel>();
        }
    }

    public class CustomerBookingDetailsViewModel
    {
        public CustomerBookingHistoryViewModel Booking { get; set; }

        public string DiscountCode { get; set; }

        public List<CustomerBookingItemViewModel> Items { get; set; }

        public List<CustomerBookingPaymentViewModel> Payments { get; set; }

        public CustomerBookingDetailsViewModel()
        {
            Booking = new CustomerBookingHistoryViewModel();
            Items = new List<CustomerBookingItemViewModel>();
            Payments = new List<CustomerBookingPaymentViewModel>();
        }
    }

    public class CustomerBookingItemViewModel
    {
        public int BookingDetailID { get; set; }
        public string EventName { get; set; }
        public string TicketType { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class CustomerBookingPaymentViewModel
    {
        public int PaymentID { get; set; }
        public string TransactionReference { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentStatus { get; set; }
        public decimal PaymentAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }
    }
}
