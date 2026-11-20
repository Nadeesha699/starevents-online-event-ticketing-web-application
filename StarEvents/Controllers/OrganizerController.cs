
using System;
using System.IO;
using System.Web.Mvc;
using StarEvents.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using StarEvents.Services;

namespace StarEvents.Controllers
{
    public class OrganizerController : Controller
    {
        private readonly DashboardService dashboardService =
            new DashboardService();

        private readonly OrganizerEventService eventService =
            new OrganizerEventService();


        private readonly OrganizerBookingService bookingService =
            new OrganizerBookingService();


        private readonly OrganizerSalesReportService salesReportService =
            new OrganizerSalesReportService();


        private readonly OrganizerProfileService profileService =
            new OrganizerProfileService();

        private readonly OrganizerTicketService ticketService =
            new OrganizerTicketService();

        private readonly TicketVerificationService ticketVerificationService =
            new TicketVerificationService();


        // --------------------------------------------------
        // CHECK ORGANIZER LOGIN
        // --------------------------------------------------

        private bool IsOrganizer()
        {
            return Session["UserID"] != null &&
                   Session["Role"] != null &&
                   Session["Role"].ToString() == "ORGANIZER";
        }

        // --------------------------------------------------
        // GET CURRENT USER ID
        // --------------------------------------------------

        private int GetCurrentUserID()
        {
            return Convert.ToInt32(Session["UserID"]);
        }

        // --------------------------------------------------
        // GET CURRENT ORGANIZER ID
        // Organizers.OrganizerID is linked to Users.UserID.
        // --------------------------------------------------

        private int GetCurrentOrganizerID()
        {
            int userId = GetCurrentUserID();

            return eventService.GetOrganizerID(userId);
        }

        // --------------------------------------------------
        // ORGANIZER DASHBOARD
        // PRESERVED EXISTING DASHBOARD ACTION
        // --------------------------------------------------

        public ActionResult Index()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = GetCurrentUserID();

            ViewBag.FullName = Session["FullName"];

            ViewBag.TotalEvents =
                dashboardService.GetOrganizerEvents(userId);

            ViewBag.PublishedEvents =
                dashboardService.GetOrganizerPublishedEvents(userId);

            ViewBag.TotalTicketsSold =
                dashboardService.GetOrganizerTicketsSold(userId);

            ViewBag.TotalBookings =
                dashboardService.GetOrganizerBookings(userId);

            ViewBag.TotalRevenue =
                dashboardService.GetOrganizerRevenue(userId);

            return View();
        }

        // --------------------------------------------------
        // MANAGE EVENTS
        // --------------------------------------------------

        [HttpGet]
        public ActionResult ManageEvents()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int organizerId = GetCurrentOrganizerID();

            if (organizerId <= 0)
            {
                return RedirectToAction("Index", "Organizer");
            }

            var events = eventService.GetOrganizerEvents(organizerId);

            return View(events);
        }

        // --------------------------------------------------
        // CREATE EVENT - GET
        // --------------------------------------------------

        [HttpGet]
        public ActionResult CreateEvent()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            OrganizerEventViewModel model =
                new OrganizerEventViewModel();

            eventService.GetDropdowns(model);

            return View(model);
        }

        // --------------------------------------------------
        // CREATE EVENT - POST
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateEvent(OrganizerEventViewModel model)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            if (model.EventDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "EventDate",
                    "Event date cannot be in the past.");
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(
                    "EndTime",
                    "End time must be later than start time.");
            }

            if (model.CategoryID <= 0)
            {
                ModelState.AddModelError(
                    "CategoryID",
                    "Please select a category.");
            }

            if (model.VenueID <= 0)
            {
                ModelState.AddModelError(
                    "VenueID",
                    "Please select a venue.");
            }

            try
            {
                model.EventImage = ReadEventImage(model.EventImageFile);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("EventImageFile", ex.Message);
            }

            if (!ModelState.IsValid)
            {
                eventService.GetDropdowns(model);

                return View(model);
            }

            int organizerId = GetCurrentOrganizerID();

            if (organizerId <= 0)
            {
                return RedirectToAction("Index", "Organizer");
            }

            bool result = eventService.CreateEvent(model, organizerId);

            if (result)
            {
                TempData["Success"] = "Event created successfully.";

                return RedirectToAction("ManageEvents");
            }

            ModelState.AddModelError(
                "",
                "Unable to create the event. Please try again.");

            eventService.GetDropdowns(model);

            return View(model);
        }

        // --------------------------------------------------
        // EDIT EVENT - GET
        // --------------------------------------------------

        [HttpGet]
        public ActionResult EditEvent(int id)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int organizerId = GetCurrentOrganizerID();

            OrganizerEventViewModel model =
                eventService.GetEvent(id, organizerId);

            if (model == null)
            {
                TempData["Error"] = "Event not found.";

                return RedirectToAction("ManageEvents");
            }

            if (model.EventStatus != "DRAFT")
            {
                TempData["Error"] =
                    "Only draft events can be edited.";

                return RedirectToAction("ManageEvents");
            }

            eventService.GetDropdowns(model);

            return View(model);
        }

        // --------------------------------------------------
        // EDIT EVENT - POST
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditEvent(OrganizerEventViewModel model)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            if (model.EventDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "EventDate",
                    "Event date cannot be in the past.");
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(
                    "EndTime",
                    "End time must be later than start time.");
            }

            if (model.CategoryID <= 0)
            {
                ModelState.AddModelError(
                    "CategoryID",
                    "Please select a category.");
            }

            if (model.VenueID <= 0)
            {
                ModelState.AddModelError(
                    "VenueID",
                    "Please select a venue.");
            }

            try
            {
                model.EventImage = ReadEventImage(model.EventImageFile);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("EventImageFile", ex.Message);
            }

            int organizerId = GetCurrentOrganizerID();

            if (!ModelState.IsValid)
            {
                eventService.GetDropdowns(model);

                // Reload existing image for the Edit page.
                var existingEvent =
                    eventService.GetEvent(model.EventID, organizerId);

                if (existingEvent != null)
                {
                    model.EventImage = existingEvent.EventImage;
                }

                return View(model);
            }

            bool result = eventService.UpdateEvent(model, organizerId);

            if (result)
            {
                TempData["Success"] = "Event updated successfully.";

                return RedirectToAction("ManageEvents");
            }

            TempData["Error"] =
                "Unable to update this event. It may no longer be a draft.";

            return RedirectToAction("ManageEvents");
        }

        // --------------------------------------------------
        // CHANGE EVENT STATUS
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeEventStatus(int id, string status)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int organizerId = GetCurrentOrganizerID();

            bool result = eventService.UpdateEventStatus(
                id,
                organizerId,
                status);

            if (result)
            {
                if (status == "PUBLISHED")
                {
                    TempData["Success"] =
                        "Event published successfully.";
                }
                else if (status == "CANCELLED")
                {
                    TempData["Success"] =
                        "Event cancelled successfully.";
                }
            }
            else
            {
                TempData["Error"] =
                    "Unable to update the event status.";
            }

            return RedirectToAction("ManageEvents");
        }

        // --------------------------------------------------
        // READ PNG IMAGE
        // Maximum size: 5 MB
        // --------------------------------------------------

        private byte[] ReadEventImage(
            System.Web.HttpPostedFileBase imageFile)
        {
            if (imageFile == null || imageFile.ContentLength == 0)
            {
                return null;
            }

            if (imageFile.ContentLength > 5 * 1024 * 1024)
            {
                throw new ArgumentException(
                    "Image size must not exceed 5 MB.");
            }

            // Check PNG file signature, not only the browser MIME type.
            byte[] signature = new byte[8];

            if (imageFile.InputStream.Length < 8)
            {
                throw new ArgumentException(
                    "Please upload a valid PNG image.");
            }

            long originalPosition = imageFile.InputStream.Position;

            imageFile.InputStream.Read(signature, 0, 8);

            imageFile.InputStream.Position = originalPosition;

            byte[] pngSignature =
            {
                137, 80, 78, 71, 13, 10, 26, 10
            };

            for (int i = 0; i < pngSignature.Length; i++)
            {
                if (signature[i] != pngSignature[i])
                {
                    throw new ArgumentException(
                        "Only PNG images are allowed.");
                }
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                imageFile.InputStream.CopyTo(memoryStream);

                return memoryStream.ToArray();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompleteEvent(int id)
        {
            int organizerId = GetCurrentOrganizerID();

            if (organizerId <= 0)
            {
                return RedirectToAction("Login", "Account");
            }

            bool completed = eventService.CompleteEvent(id, organizerId);

            if (completed)
            {
                TempData["SuccessMessage"] =
                    "Event completed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "Unable to complete this event. Make sure the event has ended and is published.";
            }

            return RedirectToAction("ManageEvents");
        }


        [HttpGet]
        public ActionResult Bookings(
            string search = "",
            string status = "",
            int eventId = 0)
        {
            int organizerId = GetCurrentOrganizerID();

            if (organizerId <= 0)
            {
                return RedirectToAction("Login", "Account");
            }

            OrganizerBookingViewModel model =
                bookingService.GetOrganizerBookings(
                    organizerId,
                    search,
                    status,
                    eventId
                );

            return View(model);
        }


        [HttpGet]
        public ActionResult SalesReports(
            DateTime? fromDate,
            DateTime? toDate,
            int eventId = 0)
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            if (fromDate.HasValue && toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                TempData["Error"] = "The start date cannot be after the end date.";
                toDate = null;
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            OrganizerEventService eventService = new OrganizerEventService();
            int organizerId = eventService.GetOrganizerID(userId);

            if (organizerId <= 0)
            {
                return RedirectToAction("Login", "Account");
            }

            OrganizerSalesReportViewModel model =
                salesReportService.GetSalesReport(
                    organizerId,
                    fromDate,
                    toDate,
                    eventId);

            return View(model);
        }


        [HttpGet]
        public ActionResult ExportSalesReportPdf(
            DateTime? fromDate,
            DateTime? toDate,
            int eventId = 0)
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            OrganizerEventService eventService = new OrganizerEventService();
            int organizerId = eventService.GetOrganizerID(userId);

            if (organizerId <= 0)
            {
                return RedirectToAction("Login", "Account");
            }

            OrganizerSalesReportViewModel model =
                salesReportService.GetSalesReport(
                    organizerId,
                    fromDate,
                    toDate,
                    eventId);

            using (MemoryStream stream = new MemoryStream())
            {
                Document document = new Document(PageSize.A4, 35, 35, 40, 40);

                PdfWriter.GetInstance(document, stream);
                document.Open();

                Font titleFont = FontFactory.GetFont(
                    FontFactory.HELVETICA_BOLD, 18);

                Font normalFont = FontFactory.GetFont(
                    FontFactory.HELVETICA, 10);

                Font boldFont = FontFactory.GetFont(
                    FontFactory.HELVETICA_BOLD, 10);

                Paragraph title = new Paragraph(
                    "StarEvents - Organizer Sales Report",
                    titleFont);

                title.Alignment = Element.ALIGN_CENTER;
                title.SpacingAfter = 15;
                document.Add(title);

                document.Add(new Paragraph(
                    "Organizer: " + Convert.ToString(Session["FullName"]),
                    normalFont));

                document.Add(new Paragraph(
                    "Report generated: " + DateTime.Now.ToString("dd MMM yyyy HH:mm"),
                    normalFont));

                document.Add(new Paragraph(
                    "From: " + (fromDate.HasValue
                        ? fromDate.Value.ToString("dd MMM yyyy")
                        : "All dates"),
                    normalFont));

                document.Add(new Paragraph(
                    "To: " + (toDate.HasValue
                        ? toDate.Value.ToString("dd MMM yyyy")
                        : "All dates"),
                    normalFont));

                document.Add(new Paragraph(" "));

                document.Add(new Paragraph(
                    "Total Bookings: " + model.TotalBookings,
                    boldFont));

                document.Add(new Paragraph(
                    "Total Tickets Sold: " + model.TotalTicketsSold,
                    boldFont));

                document.Add(new Paragraph(
                    "Total Revenue: LKR " + model.TotalRevenue.ToString("N2"),
                    boldFont));

                document.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(5);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 2f, 4f, 2f, 2f, 3f });

                string[] headers =
                {
            "Event ID",
            "Event Name",
            "Bookings",
            "Tickets",
            "Revenue (LKR)"
        };

                foreach (string header in headers)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(header, boldFont));
                    cell.BackgroundColor = new BaseColor(225, 235, 250);
                    cell.Padding = 6;
                    table.AddCell(cell);
                }

                foreach (OrganizerEventSalesItemViewModel item in model.EventSales)
                {
                    table.AddCell(new Phrase(item.EventID.ToString(), normalFont));
                    table.AddCell(new Phrase(item.EventName ?? "", normalFont));
                    table.AddCell(new Phrase(item.TotalBookings.ToString(), normalFont));
                    table.AddCell(new Phrase(item.PaidTickets.ToString(), normalFont));
                    table.AddCell(new Phrase(item.Revenue.ToString("N2"), normalFont));
                }

                document.Add(table);
                document.Close();

                return File(
                    stream.ToArray(),
                    "application/pdf",
                    "OrganizerSalesReport.pdf");
            }
        }


        [HttpGet]
        public ActionResult Profile()
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            OrganizerProfileViewModel model =
                profileService.GetProfile(userId);

            if (model == null)
            {
                return HttpNotFound();
            }

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateOrganizerProfile(
            OrganizerProfileViewModel model)
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            // Do not trust the submitted UserID.
            model.UserID = userId;

            if (!ModelState.IsValid)
            {
                return View("Profile", profileService.GetProfile(userId));
            }

            if (profileService.IsEmailAlreadyUsed(model.Email, userId))
            {
                TempData["Error"] = "This email address is already registered.";
                return RedirectToAction("Profile");
            }

            bool updated = profileService.UpdateProfile(model);

            if (updated)
            {
                Session["FullName"] = model.FullName;
                Session["Email"] = model.Email;

                TempData["Success"] = "Your profile has been updated successfully.";
            }
            else
            {
                TempData["Error"] = "Unable to update your profile.";
            }

            return RedirectToAction("Profile");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeOrganizerPassword(
            ChangeOrganizerPasswordViewModel model)
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check your password details.";
                return RedirectToAction("Profile");
            }

            string currentHash = profileService.GetPasswordHash(userId);

            if (string.IsNullOrEmpty(currentHash) ||
                !PasswordHelper.VerifyPassword(
                    model.CurrentPassword, currentHash))
            {
                TempData["Error"] = "Your current password is incorrect.";
                return RedirectToAction("Profile");
            }

            string newHash =
                PasswordHelper.HashPassword(model.NewPassword);

            bool updated =
                profileService.UpdatePassword(userId, newHash);

            if (updated)
            {
                TempData["Success"] = "Your password has been changed successfully.";
            }
            else
            {
                TempData["Error"] = "Unable to change your password.";
            }

            return RedirectToAction("Profile");
        }
        
[HttpGet]
public ActionResult ManageTickets(int? eventID)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    OrganizerTicketPageViewModel model =
        ticketService.GetManageTickets(organizerID, eventID);

    return View(model);
}

[HttpGet]
public ActionResult CreateTicket(int? eventID)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    OrganizerTicketFormViewModel model =
        new OrganizerTicketFormViewModel();

    model.Events = ticketService.GetOrganizerEvents(organizerID);

    if (eventID.HasValue)
    {
        bool ownsEvent = false;

        foreach (var item in model.Events)
        {
            if (item.Value == eventID.Value.ToString())
            {
                ownsEvent = true;
                break;
            }
        }

        if (ownsEvent)
        {
            model.EventID = eventID.Value;
        }
    }

    if (model.Events.Count == 0)
    {
        TempData["TicketError"] = "Please create an event before adding ticket types.";
        return RedirectToAction("ManageTickets");
    }

    return View(model);
}

[HttpPost]
[ValidateAntiForgeryToken]
public ActionResult CreateTicket(OrganizerTicketFormViewModel model)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    if (!ModelState.IsValid)
    {
        model.Events = ticketService.GetOrganizerEvents(organizerID);
        return View(model);
    }

    string message;

    bool success = ticketService.CreateTicket(
        organizerID, model, out message);

    if (success)
    {
        TempData["TicketSuccess"] = message;
        return RedirectToAction("ManageTickets");
    }

    ModelState.AddModelError("", message);
    model.Events = ticketService.GetOrganizerEvents(organizerID);

    return View(model);
}

[HttpGet]
public ActionResult EditTicket(int id)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    OrganizerTicketFormViewModel model =
        ticketService.GetTicketForEdit(organizerID, id);

    if (model == null)
    {
        TempData["TicketError"] = "Ticket not found or access denied.";
        return RedirectToAction("ManageTickets");
    }

    model.Events = ticketService.GetOrganizerEvents(organizerID);

    return View(model);
}

[HttpPost]
[ValidateAntiForgeryToken]
public ActionResult EditTicket(OrganizerTicketFormViewModel model)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    if (!ModelState.IsValid)
    {
        model.Events = ticketService.GetOrganizerEvents(organizerID);
        return View(model);
    }

    string message;

    bool success = ticketService.UpdateTicket(
        organizerID, model, out message);

    if (success)
    {
        TempData["TicketSuccess"] = message;
        return RedirectToAction("ManageTickets");
    }

    ModelState.AddModelError("", message);
    model.Events = ticketService.GetOrganizerEvents(organizerID);

    return View(model);
}

[HttpPost]
[ValidateAntiForgeryToken]
public ActionResult ToggleTicketStatus(int id)
{
    if (Session["UserID"] == null ||
        Session["Role"] == null ||
        Session["Role"].ToString() != "ORGANIZER")
    {
        return RedirectToAction("Login", "Account");
    }

    int organizerID = GetCurrentOrganizerID();

    string message;

    bool success = ticketService.ToggleTicketStatus(
        organizerID, id, out message);

    if (success)
    {
        TempData["TicketSuccess"] = message;
    }
    else
    {
        TempData["TicketError"] = message;
    }

    return RedirectToAction("ManageTickets");
}


        // GET: Organizer/ScanTickets
        public ActionResult ScanTickets()
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            return View(new TicketVerificationViewModel());
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyTicket(TicketVerificationViewModel model)
        {
            if (Session["UserID"] == null ||
                Session["Role"] == null ||
                Session["Role"].ToString() != "ORGANIZER")
            {
                return RedirectToAction("Login", "Account");
            }

            // Get the OrganizerID, NOT the UserID.
            int organizerID = GetCurrentOrganizerID();

            if (organizerID <= 0)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                model = ticketVerificationService.VerifyTicket(
                    organizerID,
                    model.QRCodeData
                );

                return View("TicketVerificationResult", model);
            }
            catch (Exception)
            {
                model = new TicketVerificationViewModel
                {
                    ResultStatus = "ERROR",
                    Message = "An error occurred while verifying the ticket. Please try again."
                };

                return View("TicketVerificationResult", model);
            }
        }


    }
}
