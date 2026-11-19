
using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace StarEvents.Models
{
    public class OrganizerBookingViewModel
    {
        public string Search { get; set; }

        public string Status { get; set; }

        public int EventID { get; set; }

        public List<SelectListItem> Events { get; set; }

        public List<SelectListItem> BookingStatuses { get; set; }

        public List<OrganizerBookingItemViewModel> Bookings { get; set; }

        public OrganizerBookingViewModel()
        {
            Search = "";
            Status = "";
            EventID = 0;

            Events = new List<SelectListItem>();
            BookingStatuses = new List<SelectListItem>();
            Bookings = new List<OrganizerBookingItemViewModel>();
        }
    }

    public class OrganizerBookingItemViewModel
    {
        public int BookingID { get; set; }

        public string BookingReference { get; set; }

        public string CustomerName { get; set; }

        public string CustomerEmail { get; set; }

        public string EventName { get; set; }

        public DateTime BookingDate { get; set; }

        public string BookingStatus { get; set; }

        public int TicketQuantity { get; set; }

        // Subtotal for this Organizer's event tickets,
        // not necessarily the entire multi-event booking.
        public decimal OrganizerSubtotal { get; set; }

        public string PaymentStatus { get; set; }
    }
}
