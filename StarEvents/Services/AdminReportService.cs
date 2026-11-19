
using System;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminReportService
    {
        public AdminReportViewModel GetReports(
            DateTime? startDate,
            DateTime? endDate)
        {
            AdminReportViewModel report =
                new AdminReportViewModel();

            report.StartDate = startDate;
            report.EndDate = endDate;

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                // BOOKING STATISTICS
                string bookingQuery = @"
                    SELECT
                        COUNT(*) AS TotalBookings,

                        COALESCE(SUM(
                            CASE WHEN BookingStatus = 'CONFIRMED'
                            THEN 1 ELSE 0 END), 0)
                            AS ConfirmedBookings,

                        COALESCE(SUM(
                            CASE WHEN BookingStatus = 'PENDING'
                            THEN 1 ELSE 0 END), 0)
                            AS PendingBookings,

                        COALESCE(SUM(
                            CASE WHEN BookingStatus = 'CANCELLED'
                            THEN 1 ELSE 0 END), 0)
                            AS CancelledBookings,

                        COALESCE(SUM(
                            CASE WHEN BookingStatus = 'EXPIRED'
                            THEN 1 ELSE 0 END), 0)
                            AS ExpiredBookings

                    FROM Bookings

                    WHERE
                        (@StartDate IS NULL OR
                            BookingDate >= @StartDate)

                        AND

                        (@EndDate IS NULL OR
                            BookingDate < @EndDate)";

                using (MySqlCommand command =
                    new MySqlCommand(bookingQuery, connection))
                {
                    AddDateParameters(
                        command, startDate, endDate);

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            report.TotalBookings =
                                Convert.ToInt32(reader["TotalBookings"]);

                            report.ConfirmedBookings =
                                Convert.ToInt32(reader["ConfirmedBookings"]);

                            report.PendingBookings =
                                Convert.ToInt32(reader["PendingBookings"]);

                            report.CancelledBookings =
                                Convert.ToInt32(reader["CancelledBookings"]);

                            report.ExpiredBookings =
                                Convert.ToInt32(reader["ExpiredBookings"]);
                        }
                    }
                }

                // PAYMENT STATISTICS
                string paymentQuery = @"
                    SELECT
                        COUNT(*) AS TotalPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'SUCCESS'
                            THEN 1 ELSE 0 END), 0)
                            AS SuccessfulPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'PENDING'
                            THEN 1 ELSE 0 END), 0)
                            AS PendingPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'FAILED'
                            THEN 1 ELSE 0 END), 0)
                            AS FailedPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'REFUNDED'
                            THEN 1 ELSE 0 END), 0)
                            AS RefundedPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'SUCCESS'
                            THEN PaymentAmount ELSE 0 END), 0)
                            AS TotalRevenue

                    FROM Payments

                    WHERE
                        (@StartDate IS NULL OR
                            COALESCE(PaidAt, CreatedAt) >= @StartDate)

                        AND

                        (@EndDate IS NULL OR
                            COALESCE(PaidAt, CreatedAt) < @EndDate)";

                using (MySqlCommand command =
                    new MySqlCommand(paymentQuery, connection))
                {
                    AddDateParameters(
                        command, startDate, endDate);

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            report.TotalPayments =
                                Convert.ToInt32(reader["TotalPayments"]);

                            report.SuccessfulPayments =
                                Convert.ToInt32(reader["SuccessfulPayments"]);

                            report.PendingPayments =
                                Convert.ToInt32(reader["PendingPayments"]);

                            report.FailedPayments =
                                Convert.ToInt32(reader["FailedPayments"]);

                            report.RefundedPayments =
                                Convert.ToInt32(reader["RefundedPayments"]);

                            report.TotalRevenue =
                                Convert.ToDecimal(reader["TotalRevenue"]);
                        }
                    }
                }

                // EVENT PERFORMANCE
                string eventQuery = @"
                    SELECT
                        e.EventID,
                        e.EventName,

                        COUNT(DISTINCT b.BookingID)
                            AS TotalBookings,

                        COALESCE(SUM(bd.Quantity), 0)
                            AS TicketsSold,

                        COALESCE(SUM(bd.SubTotal), 0)
                            AS TicketSales

                    FROM Events e

                    INNER JOIN Tickets t
                        ON e.EventID = t.EventID

                    INNER JOIN BookingDetails bd
                        ON t.TicketID = bd.TicketID

                    INNER JOIN Bookings b
                        ON bd.BookingID = b.BookingID

                    WHERE
                        b.BookingStatus = 'CONFIRMED'

                        AND
                        (@StartDate IS NULL OR
                            b.BookingDate >= @StartDate)

                        AND
                        (@EndDate IS NULL OR
                            b.BookingDate < @EndDate)

                    GROUP BY
                        e.EventID,
                        e.EventName

                    ORDER BY TicketsSold DESC";

                using (MySqlCommand command =
                    new MySqlCommand(eventQuery, connection))
                {
                    AddDateParameters(
                        command, startDate, endDate);

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            EventPerformanceViewModel item =
                                new EventPerformanceViewModel();

                            item.EventID =
                                Convert.ToInt32(reader["EventID"]);

                            item.EventName =
                                reader["EventName"].ToString();

                            item.TotalBookings =
                                Convert.ToInt32(reader["TotalBookings"]);

                            item.TicketsSold =
                                Convert.ToInt32(reader["TicketsSold"]);

                            item.TicketSales =
                                Convert.ToDecimal(reader["TicketSales"]);

                            report.EventPerformance.Add(item);
                        }
                    }
                }
            }

            return report;
        }

        private void AddDateParameters(
            MySqlCommand command,
            DateTime? startDate,
            DateTime? endDate)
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
        }
    }
}
