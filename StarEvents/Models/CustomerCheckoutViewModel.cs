
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerCheckoutViewModel
    {
        public int BookingID { get; set; }
        public string BookingReference { get; set; }

        public string EventName { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }

        public string DiscountCode { get; set; }
        public int? DiscountID { get; set; }

        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }

        public string BookingStatus { get; set; }

        public List<CustomerCheckoutItemViewModel> Items { get; set; }
            = new List<CustomerCheckoutItemViewModel>();
    }

    public class CustomerCheckoutItemViewModel
    {
        public int TicketID { get; set; }
        public string TicketType { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class CustomerPaymentResultViewModel
    {
        public int BookingID { get; set; }
        public string BookingReference { get; set; }
        public string PaymentStatus { get; set; }
        public string Message { get; set; }
        public decimal Amount { get; set; }
    }
}
