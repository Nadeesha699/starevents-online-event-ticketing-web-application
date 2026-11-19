
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class LoyaltyTransactionViewModel
    {
        public string SearchTerm { get; set; }

        public string TransactionType { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public int TotalTransactions { get; set; }

        public List<LoyaltyTransactionItemViewModel> Transactions { get; set; }

        public LoyaltyTransactionViewModel()
        {
            Transactions = new List<LoyaltyTransactionItemViewModel>();
        }
    }

    public class LoyaltyTransactionItemViewModel
    {
        public int LoyaltyID { get; set; }

        public int CustomerID { get; set; }

        public string CustomerName { get; set; }

        public string Email { get; set; }

        public int? BookingID { get; set; }

        public int Points { get; set; }

        public string TransactionType { get; set; }

        public string Description { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
