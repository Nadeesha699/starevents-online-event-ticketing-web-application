
using System;
using System.Collections.Generic;
using System.Web.Mvc;

using StarEvents.Services;
using StarEvents.Models;

namespace StarEvents.Controllers
{
    public class AdminController : Controller
    {
        private readonly DashboardService dashboardService =
            new DashboardService();

        private readonly AdminUserService userService =
            new AdminUserService();

        private readonly AdminVenueService adminVenueService =
            new AdminVenueService();

        private readonly AdminEventService adminEventService =
            new AdminEventService();

        private readonly AdminBookingService bookingService =
            new AdminBookingService();

        private readonly AdminPaymentService paymentService =
            new AdminPaymentService();

        private readonly AdminReportService reportService =
            new AdminReportService();

        private readonly AdminProfileService profileService =
            new AdminProfileService();

        private readonly AdminPdfReportService pdfReportService =
            new AdminPdfReportService();

        private readonly AdminDiscountService discountService =
            new AdminDiscountService();

        private readonly AdminLoyaltyService loyaltyService =
            new AdminLoyaltyService();


        // ==========================================
        // ADMIN ACCESS CHECK
        // ==========================================

        private bool IsAdmin()
        {
            return Session["UserID"] != null &&
                   Session["Role"] != null &&
                   Session["Role"].ToString() == "ADMIN";
        }


        // ==========================================
        // ADMIN DASHBOARD
        // ==========================================

        public ActionResult Index()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.FullName = Session["FullName"];

            ViewBag.TotalUsers = dashboardService.GetTotalUsers();
            ViewBag.TotalCustomers = dashboardService.GetTotalCustomers();
            ViewBag.TotalOrganizers = dashboardService.GetTotalOrganizers();
            ViewBag.TotalEvents = dashboardService.GetTotalEvents();
            ViewBag.TotalVenues = dashboardService.GetTotalVenues();
            ViewBag.TotalBookings = dashboardService.GetTotalBookings();
            ViewBag.TotalPayments = dashboardService.GetTotalPayments();
            ViewBag.TotalRevenue = dashboardService.GetTotalRevenue();

            return View();
        }


        // ==========================================
        // MANAGE USERS
        // ==========================================

        public ActionResult ManageUsers(string search, string role)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.FullName = Session["FullName"];
            ViewBag.Search = search;
            ViewBag.SelectedRole = role;

            var users = userService.GetUsers(search, role);

            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleUserStatus(
            int userId,
            bool isActive,
            string search,
            string role)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                userService.UpdateUserStatus(userId, isActive);

                TempData["SuccessMessage"] = isActive
                    ? "User account activated successfully."
                    : "User account deactivated successfully.";
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "Unable to update the user account.";
            }

            return RedirectToAction("ManageUsers", new
            {
                search = search,
                role = role
            });
        }


        // ==========================================
        // MANAGE EVENTS
        // ==========================================

        [HttpGet]
        public ActionResult ManageEvents(string searchTerm, string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ManageEventViewModel model = new ManageEventViewModel();

            model.SearchTerm = searchTerm;
            model.SelectedStatus = status;

            model.Events = adminEventService.GetEvents(
                searchTerm, status);

            model.Statuses = adminEventService.GetEventStatuses();

            adminEventService.GetEventStatistics(
                out int total,
                out int draft,
                out int published,
                out int cancelled
            );

            model.TotalEvents = total;
            model.DraftEvents = draft;
            model.PublishedEvents = published;
            model.CancelledEvents = cancelled;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PublishEvent(int eventID)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            bool result = adminEventService.PublishEvent(eventID);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                ? "Event published successfully."
                : "Unable to publish this event. It may no longer be a draft.";

            return RedirectToAction("ManageEvents");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelEvent(int eventID)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            bool result = adminEventService.CancelEvent(eventID);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                ? "Event cancelled successfully."
                : "Unable to cancel this event. Check its current status.";

            return RedirectToAction("ManageEvents");
        }

        [HttpGet]
        public ActionResult EventImage(int id)
        {
            if (!IsAdmin())
                return new HttpStatusCodeResult(403);

            var events = adminEventService.GetEvents("", "");

            var selectedEvent = events.Find(e => e.EventID == id);

            if (selectedEvent == null ||
                selectedEvent.EventImage == null ||
                selectedEvent.EventImage.Length == 0)
            {
                return HttpNotFound();
            }

            // Temporary default: JPEG.
            return File(selectedEvent.EventImage, "image/jpeg");
        }


        // ==========================================
        // MANAGE VENUES
        // ==========================================

        [HttpGet]
        public ActionResult ManageVenues(string searchTerm)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ManageVenueViewModel model = new ManageVenueViewModel();

            model.SearchTerm = searchTerm;
            model.Venues = adminVenueService.GetVenues(searchTerm);

            adminVenueService.GetVenueStatistics(
                out int total,
                out int active,
                out int inactive
            );

            model.TotalVenues = total;
            model.ActiveVenues = active;
            model.InactiveVenues = inactive;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddVenue(VenueItemViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid venue details.";

                return RedirectToAction("ManageVenues");
            }

            try
            {
                bool result = adminVenueService.AddVenue(model);

                TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                    result
                    ? "Venue added successfully."
                    : "Unable to add venue.";
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "An error occurred while adding the venue.";
            }

            return RedirectToAction("ManageVenues");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditVenue(VenueItemViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid || model.VenueID <= 0)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid venue details.";

                return RedirectToAction("ManageVenues");
            }

            try
            {
                bool result = adminVenueService.UpdateVenue(model);

                TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                    result
                    ? "Venue updated successfully."
                    : "Venue not found.";
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "An error occurred while updating the venue.";
            }

            return RedirectToAction("ManageVenues");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleVenueStatus(int venueID)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                bool result =
                    adminVenueService.ToggleVenueStatus(venueID);

                TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                    result
                    ? "Venue status updated successfully."
                    : "Venue not found.";
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "Unable to update venue status.";
            }

            return RedirectToAction("ManageVenues");
        }


        // ==========================================
        // MANAGE BOOKINGS
        // ==========================================

        [HttpGet]
        public ActionResult ManageBookings(string search, string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.FullName = Session["FullName"];
            ViewBag.Search = search;
            ViewBag.Status = status;

            ViewBag.Statistics = bookingService.GetStatistics();

            List<ManageBookingViewModel> bookings =
                bookingService.GetBookings(search, status);

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateBookingStatus(
            int bookingID,
            string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            try
            {
                bool result =
                    bookingService.UpdateBookingStatus(bookingID, status);

                TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                    result
                    ? "Booking status updated successfully."
                    : "Unable to update booking status.";
            }
            catch
            {
                TempData["ErrorMessage"] =
                    "An error occurred while updating the booking.";
            }

            return RedirectToAction("ManageBookings");
        }

        [HttpGet]
        public ActionResult BookingDetails(int bookingID)
        {
            if (!IsAdmin())
                return new HttpStatusCodeResult(403);

            if (bookingID <= 0)
                return HttpNotFound();

            var bookings = bookingService.GetBookings();

            ManageBookingViewModel booking =
                bookings.Find(b => b.BookingID == bookingID);

            if (booking == null)
                return HttpNotFound();

            return PartialView("_BookingDetails", booking);
        }


        // ==========================================
        // MANAGE PAYMENTS
        // ==========================================

        [HttpGet]
        public ActionResult ManagePayments(string search, string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.Search = search;
            ViewBag.Status = status;

            ViewBag.Statistics = paymentService.GetStatistics();

            List<ManagePaymentViewModel> payments =
                paymentService.GetPayments(search, status);

            return View(payments);
        }


        // ==========================================
        // REPORTS
        // ==========================================

        [HttpGet]
        public ActionResult Reports(
    DateTime? startDate,
    DateTime? endDate)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (startDate.HasValue &&
                endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                ModelState.AddModelError(
                    "",
                    "Start date cannot be later than end date.");

                endDate = null;
            }

            AdminReportViewModel report =
                reportService.GetReports(startDate, endDate);

            return View(report);
        }


        [HttpGet]
        public ActionResult ExportReport(
            string type,
            DateTime? startDate,
            DateTime? endDate)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (startDate.HasValue &&
                endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                TempData["ErrorMessage"] =
                    "Start date cannot be later than end date.";

                return RedirectToAction("Reports");
            }

            string[] allowedTypes =
            {
        "ALL",
        "USERS",
        "CUSTOMERS",
        "ORGANIZERS",
        "EVENTS",
        "BOOKINGS",
        "PAYMENTS"
    };

            type = (type ?? "ALL").ToUpperInvariant();

            if (Array.IndexOf(allowedTypes, type) < 0)
                type = "ALL";

            try
            {
                byte[] pdf = pdfReportService.GenerateReport(
                    type,
                    startDate,
                    endDate
                );

                string fileName =
                    "StarEvents_" +
                    type +
                    "_Report_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                    ".pdf";

                return File(
                    pdf,
                    "application/pdf",
                    fileName
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "PDF Report Error: " + ex);

                TempData["ErrorMessage"] =
                    "Unable to generate the PDF report. " +
                    "Please check the database table and column names.";

                return RedirectToAction("Reports");
            }
        }



        // ==========================================
        // ADMIN PROFILE
        // ==========================================

        [HttpGet]
        public ActionResult AdminProfile()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            int userID = Convert.ToInt32(Session["UserID"]);

            AdminProfileViewModel profile =
                profileService.GetProfile(userID);

            if (profile == null)
                return HttpNotFound("Admin profile not found.");

            return View(profile);
        }


        // UPDATE ADMIN PROFILE

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateAdminProfile(
            AdminProfileViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ModelState.Remove("Role");

            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] =
                    "Please enter a valid name and email address.";

                return RedirectToAction("AdminProfile");
            }

            int userID = Convert.ToInt32(Session["UserID"]);

            string message;

            bool updated = profileService.UpdateProfile(
                userID,
                model.FullName.Trim(),
                model.Email.Trim(),
                out message
            );

            if (updated)
            {
                Session["FullName"] = model.FullName.Trim();
                Session["Email"] = model.Email.Trim();

                TempData["ProfileSuccess"] = message;
            }
            else
            {
                TempData["ProfileError"] = message;
            }

            return RedirectToAction("AdminProfile");
        }


        // CHANGE ADMIN PASSWORD

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeAdminPassword(
            ChangeAdminPasswordViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["PasswordError"] =
                    "Please check your password fields. " +
                    "The new password must contain at least 8 characters " +
                    "and both new password fields must match.";

                return RedirectToAction("AdminProfile");
            }

            int userID = Convert.ToInt32(Session["UserID"]);

            string message;

            bool changed = profileService.ChangePassword(
                userID,
                model.CurrentPassword,
                model.NewPassword,
                out message
            );

            if (changed)
            {
                TempData["PasswordSuccess"] = message;
            }
            else
            {
                TempData["PasswordError"] = message;
            }

            return RedirectToAction("AdminProfile");
        }


        // =======================================
        // DISCOUNT MANAGEMENT
        // =======================================


        private void LoadDiscountTypes(AdminDiscountFormViewModel model)
        {
            model.DiscountTypes = new List<SelectListItem>
    {
        new SelectListItem
        {
            Text = "Percentage (%)",
            Value = "PERCENTAGE"
        },
        new SelectListItem
        {
            Text = "Fixed Amount (LKR)",
            Value = "FIXED"
        }
    };
        }

        [HttpGet]
        public ActionResult ManageDiscounts(string searchTerm, string statusFilter)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            AdminDiscountListViewModel model =
                new AdminDiscountListViewModel();

            model.SearchTerm = searchTerm;
            model.StatusFilter = string.IsNullOrWhiteSpace(statusFilter)
                ? "ALL"
                : statusFilter;

            model.Discounts = discountService.GetAllDiscounts(
                searchTerm, model.StatusFilter);

            model.TotalDiscounts = model.Discounts.Count;
            model.ActiveDiscounts = model.Discounts.FindAll(
                x => x.Status == "ACTIVE").Count;
            model.InactiveDiscounts = model.Discounts.FindAll(
                x => x.Status == "INACTIVE").Count;
            model.ExpiredDiscounts = model.Discounts.FindAll(
                x => x.Status == "EXPIRED").Count;

            return View(model);
        }

        [HttpGet]
        public ActionResult CreateDiscount()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            AdminDiscountFormViewModel model =
                new AdminDiscountFormViewModel();

            model.StartDate = DateTime.Now;
            model.EndDate = DateTime.Now.AddDays(7);
            model.IsActive = true;

            LoadDiscountTypes(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateDiscount(AdminDiscountFormViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (model.DiscountType != "PERCENTAGE" &&
                model.DiscountType != "FIXED")
            {
                ModelState.AddModelError(
                    "DiscountType", "Select a valid discount type.");
            }

            if (model.DiscountType == "PERCENTAGE" &&
                (model.DiscountValue <= 0 || model.DiscountValue > 100))
            {
                ModelState.AddModelError(
                    "DiscountValue",
                    "Percentage discount must be between 0 and 100.");
            }

            if (model.StartDate >= model.EndDate)
            {
                ModelState.AddModelError(
                    "EndDate", "End date must be after the start date.");
            }

            if (model.MaxUses.HasValue && model.MaxUses.Value < 1)
            {
                ModelState.AddModelError(
                    "MaxUses", "Maximum uses must be at least 1.");
            }

            if (!string.IsNullOrWhiteSpace(model.DiscountCode) &&
                discountService.IsDiscountCodeExists(model.DiscountCode))
            {
                ModelState.AddModelError(
                    "DiscountCode", "This discount code already exists.");
            }

            if (!ModelState.IsValid)
            {
                LoadDiscountTypes(model);
                return View(model);
            }

            bool success = discountService.CreateDiscount(model);

            if (success)
            {
                TempData["SuccessMessage"] =
                    "Discount created successfully.";

                return RedirectToAction("ManageDiscounts");
            }

            ModelState.AddModelError(
                "", "Unable to create discount.");

            LoadDiscountTypes(model);
            return View(model);
        }

        [HttpGet]
        public ActionResult EditDiscount(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            AdminDiscountViewModel discount =
                discountService.GetDiscountById(id);

            if (discount == null)
                return HttpNotFound();

            AdminDiscountFormViewModel model =
                new AdminDiscountFormViewModel
                {
                    DiscountID = discount.DiscountID,
                    DiscountCode = discount.DiscountCode,
                    Description = discount.Description,
                    DiscountType = discount.DiscountType,
                    DiscountValue = discount.DiscountValue,
                    StartDate = discount.StartDate,
                    EndDate = discount.EndDate,
                    MaxUses = discount.MaxUses,
                    IsActive = discount.IsActive
                };

            LoadDiscountTypes(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditDiscount(AdminDiscountFormViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (model.DiscountType != "PERCENTAGE" &&
                model.DiscountType != "FIXED")
            {
                ModelState.AddModelError(
                    "DiscountType", "Select a valid discount type.");
            }

            if (model.DiscountType == "PERCENTAGE" &&
                (model.DiscountValue <= 0 || model.DiscountValue > 100))
            {
                ModelState.AddModelError(
                    "DiscountValue",
                    "Percentage discount must be between 0 and 100.");
            }

            if (model.StartDate >= model.EndDate)
            {
                ModelState.AddModelError(
                    "EndDate", "End date must be after the start date.");
            }

            if (model.MaxUses.HasValue && model.MaxUses.Value < 1)
            {
                ModelState.AddModelError(
                    "MaxUses", "Maximum uses must be at least 1.");
            }

            if (!string.IsNullOrWhiteSpace(model.DiscountCode) &&
                discountService.IsDiscountCodeExists(
                    model.DiscountCode, model.DiscountID))
            {
                ModelState.AddModelError(
                    "DiscountCode", "This discount code already exists.");
            }

            if (!ModelState.IsValid)
            {
                LoadDiscountTypes(model);
                return View(model);
            }

            bool success = discountService.UpdateDiscount(model);

            if (success)
            {
                TempData["SuccessMessage"] =
                    "Discount updated successfully.";

                return RedirectToAction("ManageDiscounts");
            }

            ModelState.AddModelError(
                "", "Unable to update discount. Check the maximum usage limit.");

            LoadDiscountTypes(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleDiscountStatus(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            bool success = discountService.ToggleDiscountStatus(id);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] =
                success
                ? "Discount status updated successfully."
                : "Unable to activate this discount. It may have reached its usage limit or may no longer exist.";

            return RedirectToAction("ManageDiscounts");
        }


        // ==========================================
        // ADMIN LOYALTY POINTS
        // ==========================================

        [HttpGet]
        public ActionResult ManageLoyaltyPoints(string searchTerm = "")
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var model = loyaltyService.GetCustomers(searchTerm);

            return View(model);
        }


        // ==========================================
        // ADJUST CUSTOMER LOYALTY POINTS
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdjustLoyaltyPoints(
            AdjustLoyaltyPointsViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (model.Points <= 0)
            {
                TempData["Error"] = "Enter a valid points amount.";
                return RedirectToAction("ManageLoyaltyPoints");
            }

            if (model.AdjustmentType != "ADD" &&
                model.AdjustmentType != "DEDUCT")
            {
                TempData["Error"] = "Invalid adjustment type.";
                return RedirectToAction("ManageLoyaltyPoints");
            }

            try
            {
                bool result = loyaltyService.AdjustPoints(
                    model.CustomerID,
                    model.Points,
                    model.AdjustmentType,
                    model.Description
                );

                if (result)
                {
                    TempData["Success"] =
                        "Customer loyalty points updated successfully.";
                }
                else
                {
                    TempData["Error"] =
                        "Unable to adjust points. Check the customer balance.";
                }
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "An error occurred while adjusting loyalty points.";
            }

            return RedirectToAction("ManageLoyaltyPoints");
        }


        // ==========================================
        // LOYALTY TRANSACTIONS
        // ==========================================

        [HttpGet]
        public ActionResult LoyaltyTransactions(
            string searchTerm = "",
            string transactionType = "",
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!string.IsNullOrEmpty(transactionType) &&
                transactionType != "EARN" &&
                transactionType != "REDEEM" &&
                transactionType != "ADJUST")
            {
                transactionType = "";
            }

            if (startDate.HasValue && endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                TempData["Error"] =
                    "Start date cannot be after the end date.";

                return RedirectToAction("LoyaltyTransactions");
            }

            var model = loyaltyService.GetTransactions(
                searchTerm,
                transactionType,
                startDate,
                endDate
            );

            return View(model);
        }


        // ==========================================
        // LOYALTY SETTINGS
        // ==========================================

        [HttpGet]
        public ActionResult LoyaltySettings()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var model = loyaltyService.GetSettings();

            if (model == null)
            {
                TempData["Error"] = "Loyalty settings were not found.";

                return RedirectToAction("Index");
            }

            return View(model);
        }


        // ==========================================
        // UPDATE LOYALTY SETTINGS
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoyaltySettings(LoyaltySettingsViewModel model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                bool result = loyaltyService.UpdateSettings(model);

                if (result)
                {
                    TempData["Success"] =
                        "Loyalty settings updated successfully.";

                    return RedirectToAction("LoyaltySettings");
                }

                ModelState.AddModelError(
                    "",
                    "Unable to update loyalty settings."
                );
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "An error occurred while updating loyalty settings."
                );
            }

            return View(model);
        }


    }
}
