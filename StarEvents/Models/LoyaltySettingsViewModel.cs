
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class LoyaltySettingsViewModel
    {
        public int SettingID { get; set; }

        [Required]
        [Range(1, 100000)]
        public int PointsPerAmount { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "1000000")]
        public decimal AmountPerPoint { get; set; }

        [Required]
        [Range(1, 100000)]
        public int MinimumRedeemPoints { get; set; }

        [Required]
        [Range(typeof(decimal), "1", "100")]
        public decimal MaxRedemptionPercentage { get; set; }
    }
}
