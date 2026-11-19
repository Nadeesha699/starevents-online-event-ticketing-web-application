
using System;
using System.Collections.Generic;
using System.Web.ApplicationServices;
using System.Web.Mvc;
using StarEvents.Models;
using StarEvents.Services;

namespace StarEvents.Controllers
{
    public class CustomerController : Controller
    {
        private readonly CustomerDashboardService dashboardService =
            new CustomerDashboardService();

        private readonly CustomerEventService eventService =
            new CustomerEventService();

        private readonly CustomerBookingService bookingService =
            new CustomerBookingService();

        private readonly CustomerETicketService eTicketService =
            new CustomerETicketService();

        private readonly CustomerPaymentService paymentService =
           new CustomerPaymentService();

        private readonly CustomerProfileService profileService =
           new CustomerProfileService();

        private readonly CustomerBookingHistoryService bookingHistoryService =
           new CustomerBookingHistoryService();


        private readonly CustomerLoyaltyService loyaltyService =
            new CustomerLoyaltyService();


        private bool IsCustomer()
        {
            return Session["UserID"] != null &&
                   Session["Role"] != null &&
                   Session["Role"].ToString().ToUpper() == "CUSTOMER";
        }

        private int GetCurrentCustomerID()
        {
            if (!IsCustomer())
                return 0;

            int userID = Convert.ToInt32(Session["UserID"]);

            return dashboardService.GetCustomerID(userID);
        }

        private ActionResult CheckCustomer()
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            if (GetCurrentCustomerID() <= 0)
                return RedirectToAction("Login", "Account");

            return null;
        }

        // CUSTOMER DASHBOARD
        public ActionResult Index()
        {
            ActionResult check = CheckCustomer();

            if (check != null)
                return check;

            int customerID = GetCurrentCustomerID();

            CustomerDashboardViewModel model =
                dashboardService.GetDashboard(customerID);

            return View(model);
        }

        // BROWSE EVENTS
        public ActionResult BrowseEvents(string searchTerm, int? categoryID)
        {
            ActionResult check = CheckCustomer();

            if (check != null)
                return check;

            CustomerEventListViewModel model =
                new CustomerEventListViewModel();

            model.SearchTerm = searchTerm;
            model.CategoryID = categoryID;

            model.Events = eventService.GetPublishedEvents(
                searchTerm,
                categoryID);

            model.Categories = eventService.GetCategories();

            return View(model);
        }

        // EVENT DETAILS
        public ActionResult EventDetails(int id)
        {
            ActionResult check = CheckCustomer();

            if (check != null)
                return check;

            CustomerEventViewModel model =
                eventService.GetEventDetails(id);

            if (model == null)
                return HttpNotFound();

            return View(model);
        }


        // GET: Customer/SelectTickets
        [HttpGet]
        public ActionResult SelectTickets(int eventID)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var model = bookingService.GetTicketSelection(eventID);

                if (model == null)
                    return HttpNotFound("Event not found or no longer available.");

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("BrowseEvents");
            }
        }


        // POST: Customer/SelectTickets
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SelectTickets(int eventID, FormCollection form)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var selections = new Dictionary<int, int>();

                foreach (string key in form.AllKeys)
                {
                    if (key != null && key.StartsWith("quantity_"))
                    {
                        int ticketID;
                        int quantity;

                        if (int.TryParse(key.Substring("quantity_".Length), out ticketID) &&
                            int.TryParse(form[key], out quantity) &&
                            quantity > 0)
                        {
                            selections[ticketID] = quantity;
                        }
                    }
                }

                int bookingID = bookingService.CreatePendingBooking(
                    customerID,
                    eventID,
                    selections);

                return RedirectToAction("Checkout", new { bookingID = bookingID });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("SelectTickets", new { eventID = eventID });
            }
        }


        // GET: Customer/Checkout
        [HttpGet]
        public ActionResult Checkout(int bookingID)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var model = bookingService.GetCheckout(bookingID, customerID);

                if (model == null)
                    return HttpNotFound("Booking not found.");

                if (model.BookingStatus != "PENDING")
                    return RedirectToAction("PaymentResult", new { bookingID = bookingID });

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("BrowseEvents");
            }
        }


        // POST: Customer/ApplyDiscount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyDiscount(int bookingID, string discountCode)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                bookingService.ApplyDiscount(bookingID, customerID, discountCode);
                TempData["Success"] = "Discount code applied successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Checkout", new { bookingID = bookingID });
        }


        // POST: Customer/TestPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TestPayment(int bookingID, string result)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            if (result != "SUCCESS" && result != "FAILED")
            {
                TempData["Error"] = "Invalid test payment result.";
                return RedirectToAction("Checkout", new { bookingID = bookingID });
            }

            try
            {
                var paymentResult = bookingService.ProcessTestPayment(
                    bookingID,
                    customerID,
                    result == "SUCCESS");

                TempData["PaymentResult"] = paymentResult;
                return RedirectToAction("PaymentResult", new { bookingID = bookingID });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Checkout", new { bookingID = bookingID });
            }
        }


        // GET: Customer/PaymentResult
        [HttpGet]
        public ActionResult PaymentResult(int bookingID)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var model = bookingService.GetCheckout(bookingID, customerID);

                if (model == null)
                    return HttpNotFound("Booking not found.");

                ViewBag.PaymentResult = TempData["PaymentResult"];
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("BrowseEvents");
            }
        }

        // GET: Customer/MyETickets
        public ActionResult MyETickets()
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                // Ensure that every confirmed booking has its e-tickets.
                eTicketService.EnsureAllConfirmedBookingsIssued(customerID);

                var tickets = eTicketService.GetCustomerETickets(customerID);

                return View(tickets);
            }
            catch (Exception)
            {
                TempData["ETicketError"] =
                    "Unable to load your e-tickets. Please try again.";

                return View(new List<CustomerETicketViewModel>());
            }
        }


        // GET: Customer/ETicketDetails/5
        public ActionResult ETicketDetails(int id)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var ticket = eTicketService.GetETicketDetails(
                    customerID, id);

                if (ticket == null)
                    return HttpNotFound();

                return View(ticket);
            }
            catch (Exception)
            {
                TempData["ETicketError"] =
                    "Unable to load the selected e-ticket.";

                return RedirectToAction("MyETickets");
            }
        }

        // GET: Customer/PaymentHistory
        public ActionResult PaymentHistory(string searchTerm, string statusFilter)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var model = paymentService.GetPaymentHistory(
                    customerID,
                    searchTerm,
                    statusFilter
                );

                return View(model);
            }
            catch (Exception)
            {
                TempData["PaymentError"] =
                    "Unable to load payment history. Please try again.";

                return View(new CustomerPaymentHistoryListViewModel());
            }
        }


        // GET: Customer/PaymentDetails/5
        public ActionResult PaymentDetails(int id)
        {
            if (!IsCustomer())
                return RedirectToAction("Login", "Account");

            int customerID = GetCurrentCustomerID();

            if (customerID <= 0)
                return RedirectToAction("Login", "Account");

            try
            {
                var model = paymentService.GetPaymentDetails(
                    customerID,
                    id
                );

                if (model == null)
                    return HttpNotFound();

                return View(model);
            }
            catch (Exception)
            {
                TempData["PaymentError"] =
                    "Unable to load the selected payment details.";

                return RedirectToAction("PaymentHistory");
            }
        }

        // ========================================
        // CUSTOMER PROFILE
        // ========================================

        // GET: Customer/Profile

        [HttpGet]
        public ActionResult Profile()
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userID = Convert.ToInt32(Session["UserID"]);
            CustomerProfileViewModel model =
                profileService.GetCustomerProfile(userID);

            if (model == null)
            {
                TempData["ProfileError"] = "Customer profile could not be found.";
                return RedirectToAction("Index");
            }

            return View(model);
        }


        // ========================================
        // UPDATE CUSTOMER PROFILE
        // ========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateCustomerProfile(CustomerProfileViewModel model)
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userID = Convert.ToInt32(Session["UserID"]);

            // Never trust the posted CustomerID or UserID.
            CustomerProfileViewModel existing =
                profileService.GetCustomerProfile(userID);

            if (existing == null)
            {
                TempData["ProfileError"] = "Customer profile could not be found.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                existing.FullName = model.FullName;
                existing.Email = model.Email;
                existing.Phone = model.Phone;
                existing.Address = model.Address;

                return View("Profile", existing);
            }
            string message;

            bool success = profileService.UpdateCustomerProfile(
                userID,
                model,
                out message
            );

            if (success)
            {
                // Keep the session name synchronized with the updated profile.
                Session["FullName"] = model.FullName.Trim();

                TempData["ProfileSuccess"] = message;
            }
            else
            {
                TempData["ProfileError"] = message;
            }

            return RedirectToAction("Profile");
        }


        // ========================================
        // CHANGE CUSTOMER PASSWORD
        // ========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeCustomerPassword(
            string CurrentPassword,
            string NewPassword,
            string ConfirmPassword)
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userID = Convert.ToInt32(Session["UserID"]);

            if (string.IsNullOrWhiteSpace(CurrentPassword) ||
                string.IsNullOrWhiteSpace(NewPassword) ||
                string.IsNullOrWhiteSpace(ConfirmPassword))
            {
                TempData["PasswordError"] =
                    "Please complete all password fields.";

                return RedirectToAction("Profile");
            }

            if (NewPassword != ConfirmPassword)
            {
                TempData["PasswordError"] =
                    "The new passwords do not match.";

                return RedirectToAction("Profile");
            }

            if (NewPassword.Length < 8)
            {
                TempData["PasswordError"] =
                    "The new password must contain at least 8 characters.";

                return RedirectToAction("Profile");
            }
            string message;

            bool success = profileService.ChangeCustomerPassword(
                userID,
                CurrentPassword,
                NewPassword,
                out message
            );

            if (success)
            {
                TempData["PasswordSuccess"] = message;
            }
            else
            {
                TempData["PasswordError"] = message;
            }

            return RedirectToAction("Profile");
        }


        // ========================================
        // CUSTOMER BOOKING HISTORY
        // ========================================

        // GET: Customer/MyBookings

        [HttpGet]
        public ActionResult MyBookings(string searchTerm, string statusFilter)
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int customerID = GetCurrentCustomerID();

            CustomerBookingHistoryListViewModel model =
                bookingHistoryService.GetBookings(
                    customerID,
                    searchTerm,
                    statusFilter
                );

            return View(model);
        }


        // ========================================
        // CUSTOMER BOOKING DETAILS
        // ========================================

        // GET: Customer/BookingDetails/5

        [HttpGet]
        public ActionResult BookingDetails(int id)
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int customerID = GetCurrentCustomerID();

            CustomerBookingDetailsViewModel model =
                bookingHistoryService.GetBookingDetails(customerID, id);

            if (model == null)
            {
                TempData["BookingError"] =
                    "Booking not found or you do not have permission to view it.";

                return RedirectToAction("MyBookings");
            }

            return View(model);
        }


        // ========================================
        // CANCEL PENDING BOOKING
        // ========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelBooking(int bookingID)
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int customerID = GetCurrentCustomerID();

            string message;

            bool success = bookingHistoryService.CancelPendingBooking(
                customerID,
                bookingID,
                out message
            );

            if (success)
            {
                TempData["BookingSuccess"] = message;
            }
            else
            {
                TempData["BookingError"] = message;
            }

            return RedirectToAction("BookingDetails", new { id = bookingID });
        }


        public ActionResult LoyaltyPoints()
        {
            if (!IsCustomer())
            {
                return RedirectToAction("Login", "Account");
            }

            int customerID = GetCurrentCustomerID();

            CustomerLoyaltyViewModel model =
                loyaltyService.GetLoyaltyDetails(customerID);

            return View(model);
        }



    }
}
