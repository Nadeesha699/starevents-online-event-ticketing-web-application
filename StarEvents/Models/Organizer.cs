
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class Organizer
    {
        public int OrganizerID { get; set; }

        public int UserID { get; set; }

        [Required]
        [StringLength(150)]
        public string BusinessName { get; set; }

        [Required]
        [StringLength(20)]
        public string ContactNumber { get; set; }

        [StringLength(255)]
        public string BusinessAddress { get; set; }
    }
}
