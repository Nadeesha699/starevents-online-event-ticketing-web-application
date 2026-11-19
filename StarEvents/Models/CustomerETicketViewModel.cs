using System;

namespace StarEvents.Models
{
    public class CustomerETicketViewModel
    {
        public int ETicketID { get; set; }
        public int BookingDetailID { get; set; }
        public int BookingID { get; set; }

        public string BookingReference { get; set; }
        public string TicketCode { get; set; }
        public string QRCodeData { get; set; }
        public string QRCodeImageBase64 { get; set; }

        public string TicketType { get; set; }
        public string EventName { get; set; }
        public string VenueName { get; set; }
        public string VenueLocation { get; set; }

        public DateTime EventDate { get; set; }
        public TimeSpan StartTime { get; set; }

        public string TicketStatus { get; set; }
        public DateTime IssuedAt { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}