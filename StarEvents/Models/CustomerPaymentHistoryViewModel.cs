using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerPaymentHistoryViewModel
    {
        public int PaymentID { get; set; }
        public int BookingID { get; set; }

        public string BookingReference { get; set; }
        public string TransactionReference { get; set; }

        public string PaymentMethod { get; set; }
        public string PaymentStatus { get; set; }
        public string GatewayName { get; set; }

        public decimal PaymentAmount { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }

        public string EventName { get; set; }
        public int TicketQuantity { get; set; }
    }

    public class CustomerPaymentHistoryListViewModel
    {
        public string SearchTerm { get; set; }
        public string StatusFilter { get; set; }

        public List<CustomerPaymentHistoryViewModel> Payments
        {
            get;
            set;
        }

        public CustomerPaymentHistoryListViewModel()
        {
            Payments = new List<CustomerPaymentHistoryViewModel>();
        }
    }

    public class CustomerPaymentDetailsViewModel
    {
        public CustomerPaymentHistoryViewModel Payment { get; set; }

        public decimal BookingTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }

        public List<CustomerPaymentItemViewModel> Items { get; set; }

        public CustomerPaymentDetailsViewModel()
        {
            Payment = new CustomerPaymentHistoryViewModel();
            Items = new List<CustomerPaymentItemViewModel>();
        }
    }

    public class CustomerPaymentItemViewModel
    {
        public string EventName { get; set; }
        public string TicketType { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }
}