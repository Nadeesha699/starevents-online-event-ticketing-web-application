using System;

namespace StarEvents.Models
{
    public class TicketVerificationViewModel
    {
        public string QRCodeData { get; set; }
        public string TicketCode { get; set; }

        public bool IsSuccessful { get; set; }

        public string ResultStatus { get; set; }
        public string Message { get; set; }

        public int ETicketID { get; set; }
        public string EventName { get; set; }
        public string TicketType { get; set; }
        public string BookingReference { get; set; }

        public string TicketStatus { get; set; }

        public DateTime? EventDate { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}