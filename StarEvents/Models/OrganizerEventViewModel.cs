
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;

namespace StarEvents.Models
{
    public class OrganizerEventViewModel
    {
        public int EventID { get; set; }

        public int OrganizerID { get; set; }

        [Required(ErrorMessage = "Please enter the event name.")]
        [StringLength(150, ErrorMessage = "Event name cannot exceed 150 characters.")]
        public string EventName { get; set; }

        [Required(ErrorMessage = "Please enter the event description.")]
        public string Description { get; set; }

        // PNG image stored in the Events.EventImage LONGBLOB column.
        public byte[] EventImage { get; set; }

        // Uploaded image from the Create/Edit form.
        public HttpPostedFileBase EventImageFile { get; set; }

        [Required(ErrorMessage = "Please select the event date.")]
        [DataType(DataType.Date)]
        public DateTime EventDate { get; set; }

        [Required(ErrorMessage = "Please select the starting time.")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Please select the ending time.")]
        public TimeSpan EndTime { get; set; }

        [Required(ErrorMessage = "Please select a category.")]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Please select a venue.")]
        public int VenueID { get; set; }

        public string CategoryName { get; set; }

        public string VenueName { get; set; }

        public string VenueLocation { get; set; }

        public string EventStatus { get; set; }

        public DateTime? CreatedAt { get; set; }

        // Event list for ManageEvents.
        public List<OrganizerEventViewModel> Events { get; set; }

        // Dropdown data for CreateEvent and EditEvent.
        public List<SelectListItem> Categories { get; set; }

        public List<SelectListItem> Venues { get; set; }

        public OrganizerEventViewModel()
        {
            Events = new List<OrganizerEventViewModel>();

            Categories = new List<SelectListItem>();

            Venues = new List<SelectListItem>();

            EventDate = DateTime.Today;

            EventStatus = "DRAFT";
        }
    }
}
