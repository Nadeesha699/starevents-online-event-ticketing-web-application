
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerLoyaltyViewModel
    {
        public int LoyaltyBalance { get; set; }
        public int TotalEarned { get; set; }
        public int TotalRedeemed { get; set; }
        public int TotalAdjusted { get; set; }

        public List<CustomerLoyaltyTransactionViewModel> Transactions
        {
            get;
            set;
        } = new List<CustomerLoyaltyTransactionViewModel>();
    }

    public class CustomerLoyaltyTransactionViewModel
    {
        public int LoyaltyID { get; set; }
        public int? BookingID { get; set; }
        public string BookingReference { get; set; }
        public string EventName { get; set; }

        public int Points { get; set; }
        public string TransactionType { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
