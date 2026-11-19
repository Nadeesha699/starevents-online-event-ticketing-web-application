
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class CustomerEventViewModel
    {
        public int EventID { get; set; }
        public string EventName { get; set; }
        public string Description { get; set; }
        public DateTime EventDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public string CategoryName { get; set; }
        public string VenueName { get; set; }
        public string Location { get; set; }
        public string VenueAddress { get; set; }

        public string ImageBase64 { get; set; }

        public decimal? MinimumTicketPrice { get; set; }
        public int AvailableTickets { get; set; }
    }

    public class CustomerEventListViewModel
    {
        public string SearchTerm { get; set; }
        public int? CategoryID { get; set; }

        public List<CustomerEventViewModel> Events { get; set; }
            = new List<CustomerEventViewModel>();

        public List<CustomerCategoryViewModel> Categories { get; set; }
            = new List<CustomerCategoryViewModel>();
    }

    public class CustomerCategoryViewModel
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
    }
}
