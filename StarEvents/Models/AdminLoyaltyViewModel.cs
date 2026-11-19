
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class AdminLoyaltyViewModel
    {
        public string SearchTerm { get; set; }

        public int TotalCustomers { get; set; }

        public int TotalPointsIssued { get; set; }

        public int TotalPointsRedeemed { get; set; }

        public int TotalPointsBalance { get; set; }

        public List<AdminLoyaltyCustomerViewModel> Customers { get; set; }

        public AdminLoyaltyViewModel()
        {
            Customers = new List<AdminLoyaltyCustomerViewModel>();
        }
    }

    public class AdminLoyaltyCustomerViewModel
    {
        public int CustomerID { get; set; }

        public int UserID { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }

        public int PointsBalance { get; set; }

        public int TotalEarned { get; set; }

        public int TotalRedeemed { get; set; }
    }

    public class AdjustLoyaltyPointsViewModel
    {
        public int CustomerID { get; set; }

        public string CustomerName { get; set; }

        public int Points { get; set; }

        public string AdjustmentType { get; set; }

        public string Description { get; set; }
    }
}
