
using System;
using System.Collections.Generic;

namespace StarEvents.Models
{
    public class ManageEventViewModel
    {
        public string SearchTerm { get; set; }
        public string SelectedStatus { get; set; }

        public List<string> Statuses { get; set; }

        public List<ManageEventItemViewModel> Events { get; set; }

        public int TotalEvents { get; set; }
        public int DraftEvents { get; set; }
        public int PublishedEvents { get; set; }
        public int CancelledEvents { get; set; }

        public ManageEventViewModel()
        {
            Events = new List<ManageEventItemViewModel>();
            Statuses = new List<string>();
        }
    }

    public class ManageEventItemViewModel
    {
        public int EventID { get; set; }
        public int OrganizerID { get; set; }
        public int CategoryID { get; set; }
        public int VenueID { get; set; }

        public string EventName { get; set; }
        public string Description { get; set; }

        // BLOB image data from MySQL
        public byte[] EventImage { get; set; }

        // Image MIME type, e.g. image/jpeg or image/png
        public string EventImageContentType { get; set; }

        public string OrganizerName { get; set; }
        public string OrganizerBusinessName { get; set; }

        public string CategoryName { get; set; }
        public string VenueName { get; set; }

        public DateTime EventDate { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }

        public string EventStatus { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
