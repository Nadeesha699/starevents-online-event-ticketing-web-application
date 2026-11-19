
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace StarEvents.Models
{
    public class OrganizerTicketViewModel
    {
        public int TicketID { get; set; }
        public int EventID { get; set; }
        public string EventName { get; set; }
        public string TicketType { get; set; }
        public string Description { get; set; }
        public decimal TicketPrice { get; set; }
        public int TotalQuantity { get; set; }
        public int SoldQuantity { get; set; }
        public int RemainingQuantity
        {
            get { return TotalQuantity - SoldQuantity; }
        }
        public bool IsActive { get; set; }
    }

    public class OrganizerTicketPageViewModel
    {
        public OrganizerTicketPageViewModel()
        {
            Tickets = new List<OrganizerTicketViewModel>();
            Events = new List<SelectListItem>();
        }

        public int? SelectedEventID { get; set; }
        public List<OrganizerTicketViewModel> Tickets { get; set; }
        public List<SelectListItem> Events { get; set; }

        public int TotalTicketTypes { get; set; }
        public int ActiveTicketTypes { get; set; }
        public int TotalQuantity { get; set; }
        public int SoldQuantity { get; set; }
    }

    public class OrganizerTicketFormViewModel
    {
        public OrganizerTicketFormViewModel()
        {
            Events = new List<SelectListItem>();
        }

        public int TicketID { get; set; }

        [Required(ErrorMessage = "Please select an event.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid event.")]
        public int EventID { get; set; }

        [Required(ErrorMessage = "Ticket type is required.")]
        [StringLength(100, ErrorMessage = "Ticket type cannot exceed 100 characters.")]
        public string TicketType { get; set; }

        [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Ticket price is required.")]
        [Range(typeof(decimal), "0.01", "99999999.99",
            ErrorMessage = "Enter a valid ticket price greater than zero.")]
        public decimal TicketPrice { get; set; }

        [Required(ErrorMessage = "Total quantity is required.")]
        [Range(1, 1000000, ErrorMessage = "Quantity must be at least 1.")]
        public int TotalQuantity { get; set; }

        public int SoldQuantity { get; set; }

        public List<SelectListItem> Events { get; set; }
    }
}
