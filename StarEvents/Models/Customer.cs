
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class Customer
    {
        public int CustomerID { get; set; }

        public int UserID { get; set; }

        [Required]
        [StringLength(20)]
        public string Phone { get; set; }

        [StringLength(255)]
        public string Address { get; set; }

        public int LoyaltyBalance { get; set; }
    }
}
