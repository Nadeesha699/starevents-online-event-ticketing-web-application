
using System;
using System.Data;
using System.IO;
using MySql.Data.MySqlClient;
using iTextSharp.text;
using iTextSharp.text.pdf;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class AdminPdfReportService
    {
        private DataTable GetData(
            string sql,
            DateTime? startDate,
            DateTime? endDate)
        {
            DataTable table = new DataTable();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                using (MySqlCommand command =
                    new MySqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue(
                        "@StartDate",
                        startDate.HasValue
                            ? (object)startDate.Value.Date
                            : DBNull.Value);

                    command.Parameters.AddWithValue(
                        "@EndDate",
                        endDate.HasValue
                            ? (object)endDate.Value.Date.AddDays(1)
                            : DBNull.Value);

                    using (MySqlDataAdapter adapter =
                        new MySqlDataAdapter(command))
                    {
                        adapter.Fill(table);
                    }
                }
            }

            return table;
        }

        private string DateFilter(string column)
        {
            return
                " AND (@StartDate IS NULL OR " +
                column + " >= @StartDate) " +
                " AND (@EndDate IS NULL OR " +
                column + " < @EndDate) ";
        }

        private DataTable GetUsers(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT
                    UserID,
                    FullName,
                    Email,
                    Role,
                    IsActive,
                    CreatedAt
                FROM Users
                WHERE 1 = 1 " +
                DateFilter("CreatedAt") +
                " ORDER BY UserID DESC";

            return GetData(sql, startDate, endDate);
        }

        private DataTable GetCustomers(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT
                    c.*,
                    u.FullName,
                    u.Email,
                    u.Role,
                    u.IsActive,
                    u.CreatedAt AS AccountCreatedAt
                FROM Customers c
                INNER JOIN Users u
                    ON c.UserID = u.UserID
                WHERE u.Role = 'CUSTOMER' " +
                DateFilter("u.CreatedAt") +
                " ORDER BY c.CustomerID DESC";

            return GetData(sql, startDate, endDate);
        }

        private DataTable GetOrganizers(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT
                    o.*,
                    u.FullName,
                    u.Email,
                    u.Role,
                    u.IsActive,
                    u.CreatedAt AS AccountCreatedAt
                FROM Organizers o
                INNER JOIN Users u
                    ON o.UserID = u.UserID
                WHERE u.Role = 'ORGANIZER' " +
                DateFilter("u.CreatedAt") +
                " ORDER BY o.OrganizerID DESC";

            return GetData(sql, startDate, endDate);
        }

        private DataTable GetEvents(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT *
                FROM Events
                WHERE 1 = 1 " +
                DateFilter("CreatedAt") +
                " ORDER BY EventID DESC";

            return GetData(sql, startDate, endDate);
        }

        private DataTable GetBookings(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT
                    b.*,
                    c.CustomerID,
                    u.FullName AS CustomerName,
                    u.Email AS CustomerEmail
                FROM Bookings b
                INNER JOIN Customers c
                    ON b.CustomerID = c.CustomerID
                INNER JOIN Users u
                    ON c.UserID = u.UserID
                WHERE 1 = 1 " +
                DateFilter("b.BookingDate") +
                " ORDER BY b.BookingID DESC";

            return GetData(sql, startDate, endDate);
        }

        private DataTable GetPayments(
            DateTime? startDate,
            DateTime? endDate)
        {
            string sql = @"
                SELECT
                    p.*,
                    b.BookingReference,
                    u.FullName AS CustomerName,
                    u.Email AS CustomerEmail
                FROM Payments p
                INNER JOIN Bookings b
                    ON p.BookingID = b.BookingID
                INNER JOIN Customers c
                    ON b.CustomerID = c.CustomerID
                INNER JOIN Users u
                    ON c.UserID = u.UserID
                WHERE 1 = 1 " +
                DateFilter("COALESCE(p.PaidAt, p.CreatedAt)") +
                " ORDER BY p.PaymentID DESC";

            return GetData(sql, startDate, endDate);
        }

        public byte[] GenerateReport(
            string reportType,
            DateTime? startDate,
            DateTime? endDate)
        {
            reportType =
                (reportType ?? "ALL").ToUpperInvariant();

            using (MemoryStream stream = new MemoryStream())
            {
                Document document = new Document(
                    PageSize.A4.Rotate(),
                    25, 25, 30, 30);

                PdfWriter writer =
                    PdfWriter.GetInstance(document, stream);

                document.Open();

                Font titleFont = FontFactory.GetFont(
                    FontFactory.HELVETICA_BOLD,
                    19,
                    new BaseColor(16, 43, 85));

                Font smallFont = FontFactory.GetFont(
                    FontFactory.HELVETICA,
                    9,
                    BaseColor.GRAY);

                Paragraph title = new Paragraph(
                    "StarEvents Administration Report",
                    titleFont);

                title.Alignment = Element.ALIGN_CENTER;
                title.SpacingAfter = 8;

                document.Add(title);

                string startText = startDate.HasValue
                    ? startDate.Value.ToString("dd MMM yyyy")
                    : "All dates";

                string endText = endDate.HasValue
                    ? endDate.Value.ToString("dd MMM yyyy")
                    : "Present";

                Paragraph info = new Paragraph(
                    "Report Type: " + reportType +
                    "\nGenerated: " +
                    DateTime.Now.ToString("dd MMM yyyy HH:mm") +
                    "\nPeriod: " + startText + " - " + endText,
                    smallFont);

                info.Alignment = Element.ALIGN_CENTER;
                info.SpacingAfter = 20;

                document.Add(info);

                if (reportType == "ALL" || reportType == "USERS")
                    AddSection(document, "Registered Users",
                        GetUsers(startDate, endDate));

                if (reportType == "ALL" || reportType == "CUSTOMERS")
                    AddSection(document, "Customer Details",
                        GetCustomers(startDate, endDate));

                if (reportType == "ALL" || reportType == "ORGANIZERS")
                    AddSection(document, "Organizer Details",
                        GetOrganizers(startDate, endDate));

                if (reportType == "ALL" || reportType == "EVENTS")
                    AddSection(document, "Event Details",
                        GetEvents(startDate, endDate));

                if (reportType == "ALL" || reportType == "BOOKINGS")
                    AddSection(document, "Booking Details",
                        GetBookings(startDate, endDate));

                if (reportType == "ALL" || reportType == "PAYMENTS")
                    AddSection(document, "Payment Details",
                        GetPayments(startDate, endDate));

                document.Close();
                writer.Close();

                return stream.ToArray();
            }
        }

        private void AddSection(
            Document document,
            string heading,
            DataTable data)
        {
            Font headingFont = FontFactory.GetFont(
                FontFactory.HELVETICA_BOLD,
                13,
                new BaseColor(37, 99, 235));

            Font cellFont = FontFactory.GetFont(
                FontFactory.HELVETICA,
                7,
                BaseColor.BLACK);

            Font headerFont = FontFactory.GetFont(
                FontFactory.HELVETICA_BOLD,
                7,
                BaseColor.WHITE);

            Paragraph sectionTitle =
                new Paragraph(heading, headingFont);

            sectionTitle.SpacingBefore = 12;
            sectionTitle.SpacingAfter = 8;

            document.Add(sectionTitle);

            if (data == null || data.Rows.Count == 0)
            {
                document.Add(new Paragraph(
                    "No records found for this report period.",
                    cellFont));

                document.Add(new Paragraph(" "));
                return;
            }

            PdfPTable table =
                new PdfPTable(data.Columns.Count);

            table.WidthPercentage = 100;
            table.HeaderRows = 1;
            table.SplitLate = false;

            foreach (DataColumn column in data.Columns)
            {
                PdfPCell header = new PdfPCell(
                    new Phrase(column.ColumnName, headerFont));

                header.BackgroundColor =
                    new BaseColor(16, 43, 85);

                header.HorizontalAlignment =
                    Element.ALIGN_CENTER;

                header.Padding = 5;

                table.AddCell(header);
            }

            foreach (DataRow row in data.Rows)
            {
                foreach (DataColumn column in data.Columns)
                {
                    object value = row[column];

                    string text = "";

                    if (value != DBNull.Value && value != null)
                    {
                        if (value is DateTime)
                        {
                            text = Convert.ToDateTime(value)
                                .ToString("dd MMM yyyy HH:mm");
                        }
                        else
                        {
                            text = Convert.ToString(value);
                        }
                    }

                    PdfPCell cell = new PdfPCell(
                        new Phrase(text, cellFont));

                    cell.Padding = 4;

                    table.AddCell(cell);
                }
            }

            document.Add(table);
            document.Add(new Paragraph(" "));
        }
    }
}
