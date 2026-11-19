
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class ManageVenueViewModel
    {
        public string SearchTerm { get; set; }

        public List<VenueItemViewModel> Venues { get; set; }

        public int TotalVenues { get; set; }
        public int ActiveVenues { get; set; }
        public int InactiveVenues { get; set; }

        public ManageVenueViewModel()
        {
            Venues = new List<VenueItemViewModel>();
        }
    }

    public class VenueItemViewModel
    {
        public int VenueID { get; set; }

        [Required(ErrorMessage = "Venue name is required.")]
        [StringLength(150)]
        public string VenueName { get; set; }

        [Required(ErrorMessage = "Location is required.")]
        [StringLength(200)]
        public string Location { get; set; }

        [StringLength(255)]
        public string Address { get; set; }

        [Required(ErrorMessage = "Capacity is required.")]
        [Range(1, 1000000, ErrorMessage = "Enter a valid capacity.")]
        public int Capacity { get; set; }

        public string Description { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
