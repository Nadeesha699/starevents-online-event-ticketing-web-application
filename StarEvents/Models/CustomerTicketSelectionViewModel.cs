
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerTicketSelectionViewModel
    {
        public int EventID { get; set; }
        public string EventName { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }

        public List<CustomerTicketOptionViewModel> Tickets { get; set; }
            = new List<CustomerTicketOptionViewModel>();
    }

    public class CustomerTicketOptionViewModel
    {
        public int TicketID { get; set; }
        public string TicketType { get; set; }
        public string Description { get; set; }
        public decimal TicketPrice { get; set; }
        public int TotalQuantity { get; set; }
        public int SoldQuantity { get; set; }
        public int AvailableQuantity
        {
            get { return Math.Max(0, TotalQuantity - SoldQuantity); }
        }

        public int SelectedQuantity { get; set; }
    }
}
