
using System;

namespace StarEvents.Models
{
    public class ManagePaymentViewModel
    {
        public int PaymentID { get; set; }
        public int BookingID { get; set; }

        public string BookingReference { get; set; }

        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }

        public string TransactionReference { get; set; }
        public string PaymentMethod { get; set; }
        public decimal PaymentAmount { get; set; }
        public string PaymentStatus { get; set; }
        public string GatewayName { get; set; }

        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PaymentStatisticsViewModel
    {
        public int TotalPayments { get; set; }
        public int PendingPayments { get; set; }
        public int SuccessfulPayments { get; set; }
        public int FailedPayments { get; set; }
        public int RefundedPayments { get; set; }

        public decimal TotalRevenue { get; set; }
    }
}
