
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace StarEvents.Models
{
    public class AdminDiscountViewModel
    {
        public int DiscountID { get; set; }

        public string DiscountCode { get; set; }

        public string Description { get; set; }

        public string DiscountType { get; set; }

        public decimal DiscountValue { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public int? MaxUses { get; set; }

        public int UsedCount { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public string Status
        {
            get
            {
                if (!IsActive)
                    return "INACTIVE";

                if (DateTime.Now < StartDate)
                    return "UPCOMING";

                if (DateTime.Now > EndDate)
                    return "EXPIRED";

                if (MaxUses.HasValue && UsedCount >= MaxUses.Value)
                    return "LIMIT REACHED";

                return "ACTIVE";
            }
        }

        public string DiscountDisplay
        {
            get
            {
                return DiscountType == "PERCENTAGE"
                    ? DiscountValue.ToString("0.##") + "%"
                    : "LKR " + DiscountValue.ToString("N2");
            }
        }
    }

    public class AdminDiscountListViewModel
    {
        public AdminDiscountListViewModel()
        {
            Discounts = new List<AdminDiscountViewModel>();
        }

        public string SearchTerm { get; set; }

        public string StatusFilter { get; set; }

        public List<AdminDiscountViewModel> Discounts { get; set; }

        public int TotalDiscounts { get; set; }

        public int ActiveDiscounts { get; set; }

        public int InactiveDiscounts { get; set; }

        public int ExpiredDiscounts { get; set; }
    }

    public class AdminDiscountFormViewModel
    {
        public int DiscountID { get; set; }

        [Required(ErrorMessage = "Discount code is required.")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$",
            ErrorMessage = "Use only letters, numbers, hyphens and underscores.")]
        public string DiscountCode { get; set; }

        [StringLength(255)]
        public string Description { get; set; }

        [Required]
        public string DiscountType { get; set; }

        [Required(ErrorMessage = "Discount value is required.")]
        [Range(typeof(decimal), "0.01", "99999999",
            ErrorMessage = "Discount value must be greater than zero.")]
        public decimal DiscountValue { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Maximum uses must be at least 1.")]
        public int? MaxUses { get; set; }

        public bool IsActive { get; set; }

        public List<SelectListItem> DiscountTypes { get; set; }
    }
}
