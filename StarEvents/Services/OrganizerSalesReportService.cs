
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;
using System.Web.Mvc;

namespace StarEvents.Services
{
    public class OrganizerSalesReportService
    {
        public OrganizerSalesReportViewModel GetSalesReport(
            int organizerId,
            DateTime? fromDate,
            DateTime? toDate,
            int eventId)
        {
            OrganizerSalesReportViewModel model =
                new OrganizerSalesReportViewModel();

            model.FromDate = fromDate;
            model.ToDate = toDate;
            model.EventID = eventId;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                LoadEvents(con, model, organizerId);

                string sql = @"
                    SELECT
                        e.EventID,
                        e.EventName,
                        COUNT(DISTINCT b.BookingID) AS TotalBookings,

                        COALESCE(SUM(bd.Quantity), 0) AS TicketsSold,

                        COALESCE(
                            SUM(
                                CASE
                                    WHEN p.IsPaid = 1 THEN bd.Quantity
                                    ELSE 0
                                END
                            ), 0
                        ) AS PaidTickets,

                        COALESCE(
                            SUM(
                                CASE
                                    WHEN p.IsPaid = 1 THEN bd.SubTotal
                                    ELSE 0
                                END
                            ), 0
                        ) AS Revenue

                    FROM Events e

                    LEFT JOIN Tickets t
                        ON e.EventID = t.EventID

                    LEFT JOIN BookingDetails bd
                        ON t.TicketID = bd.TicketID

                    LEFT JOIN Bookings b
                        ON bd.BookingID = b.BookingID

                    LEFT JOIN
                    (
                        SELECT
                            BookingID,
                            MAX(
                                CASE
                                    WHEN PaymentStatus = 'SUCCESS'
                                    THEN 1
                                    ELSE 0
                                END
                            ) AS IsPaid
                        FROM Payments
                        GROUP BY BookingID
                    ) p
                        ON b.BookingID = p.BookingID

                    WHERE e.OrganizerID = @OrganizerID

                    AND (@EventID = 0 OR e.EventID = @EventID)

                    AND (@FromDate IS NULL
                         OR b.BookingDate >= @FromDate)

                    AND (@ToDate IS NULL
                         OR b.BookingDate < DATE_ADD(@ToDate, INTERVAL 1 DAY))

                    GROUP BY e.EventID, e.EventName

                    ORDER BY e.EventDate DESC;";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerId);
                    cmd.Parameters.AddWithValue("@EventID", eventId);

                    cmd.Parameters.AddWithValue(
                        "@FromDate",
                        fromDate.HasValue
                            ? (object)fromDate.Value.Date
                            : DBNull.Value);

                    cmd.Parameters.AddWithValue(
                        "@ToDate",
                        toDate.HasValue
                            ? (object)toDate.Value.Date
                            : DBNull.Value);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            OrganizerEventSalesItemViewModel item =
                                new OrganizerEventSalesItemViewModel();

                            item.EventID = Convert.ToInt32(reader["EventID"]);
                            item.EventName = reader["EventName"].ToString();
                            item.TotalBookings = Convert.ToInt32(reader["TotalBookings"]);
                            item.TicketsSold = Convert.ToInt32(reader["TicketsSold"]);
                            item.PaidTickets = Convert.ToInt32(reader["PaidTickets"]);
                            item.Revenue = Convert.ToDecimal(reader["Revenue"]);

                            model.EventSales.Add(item);
                        }
                    }
                }

                foreach (OrganizerEventSalesItemViewModel item in model.EventSales)
                {
                    model.TotalBookings += item.TotalBookings;
                    model.TotalTicketsSold += item.PaidTickets;
                    model.TotalRevenue += item.Revenue;
                }

                LoadPaymentSummary(
                    con,
                    model,
                    organizerId,
                    fromDate,
                    toDate,
                    eventId);
            }

            return model;
        }

        private void LoadEvents(
            MySqlConnection con,
            OrganizerSalesReportViewModel model,
            int organizerId)
        {
            string sql = @"
                SELECT EventID, EventName
                FROM Events
                WHERE OrganizerID = @OrganizerID
                ORDER BY EventName;";

            using (MySqlCommand cmd = new MySqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@OrganizerID", organizerId);

                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        model.Events.Add(new SelectListItem
                        {
                            Value = reader["EventID"].ToString(),
                            Text = reader["EventName"].ToString(),
                            Selected = Convert.ToInt32(reader["EventID"]) == model.EventID
                        });
                    }
                }
            }
        }

        private void LoadPaymentSummary(
            MySqlConnection con,
            OrganizerSalesReportViewModel model,
            int organizerId,
            DateTime? fromDate,
            DateTime? toDate,
            int eventId)
        {
            string sql = @"
                SELECT
                    p.PaymentStatus,
                    COUNT(DISTINCT p.BookingID) AS BookingCount

                FROM Payments p

                INNER JOIN Bookings b
                    ON p.BookingID = b.BookingID

                INNER JOIN BookingDetails bd
                    ON b.BookingID = bd.BookingID

                INNER JOIN Tickets t
                    ON bd.TicketID = t.TicketID

                INNER JOIN Events e
                    ON t.EventID = e.EventID

                WHERE e.OrganizerID = @OrganizerID

                AND (@EventID = 0 OR e.EventID = @EventID)

                AND (@FromDate IS NULL
                     OR b.BookingDate >= @FromDate)

                AND (@ToDate IS NULL
                     OR b.BookingDate < DATE_ADD(@ToDate, INTERVAL 1 DAY))

                GROUP BY p.PaymentStatus
                ORDER BY p.PaymentStatus;";

            using (MySqlCommand cmd = new MySqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@OrganizerID", organizerId);
                cmd.Parameters.AddWithValue("@EventID", eventId);

                cmd.Parameters.AddWithValue(
                    "@FromDate",
                    fromDate.HasValue
                        ? (object)fromDate.Value.Date
                        : DBNull.Value);

                cmd.Parameters.AddWithValue(
                    "@ToDate",
                    toDate.HasValue
                        ? (object)toDate.Value.Date
                        : DBNull.Value);

                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        model.PaymentSummary.Add(
                            new OrganizerPaymentSummaryViewModel
                            {
                                PaymentStatus = reader["PaymentStatus"].ToString(),
                                BookingCount = Convert.ToInt32(reader["BookingCount"])
                            });
                    }
                }
            }
        }
    }
}
