
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.Web.Mvc;
using StarEvents.Models;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class OrganizerBookingService
    {
        public OrganizerBookingViewModel GetOrganizerBookings(
            int organizerId,
            string search = "",
            string status = "",
            int eventId = 0)
        {
            OrganizerBookingViewModel model =
                new OrganizerBookingViewModel();

            model.Search = search ?? "";
            model.Status = status ?? "";
            model.EventID = eventId;

            LoadEvents(model, organizerId);
            LoadStatuses(model);

            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT
                        b.BookingID,
                        b.BookingReference,
                        u.FullName AS CustomerName,
                        u.Email AS CustomerEmail,
                        e.EventName,
                        b.BookingDate,
                        b.BookingStatus,
                        SUM(bd.Quantity) AS TicketQuantity,
                        SUM(bd.SubTotal) AS OrganizerSubtotal,
                        COALESCE(pay.PaymentStatus, 'NOT PAID')
                            AS PaymentStatus

                    FROM BookingDetails bd

                    INNER JOIN Bookings b
                        ON bd.BookingID = b.BookingID

                    INNER JOIN Tickets t
                        ON bd.TicketID = t.TicketID

                    INNER JOIN Events e
                        ON t.EventID = e.EventID

                    INNER JOIN Customers c
                        ON b.CustomerID = c.CustomerID

                    INNER JOIN Users u
                        ON c.UserID = u.UserID

                    LEFT JOIN
                    (
                        SELECT
                            BookingID,
                            GROUP_CONCAT(
                                DISTINCT PaymentStatus
                                ORDER BY PaymentID
                                SEPARATOR ', '
                            ) AS PaymentStatus
                        FROM Payments
                        GROUP BY BookingID
                    ) pay
                        ON b.BookingID = pay.BookingID

                    WHERE e.OrganizerID = @OrganizerID

                    AND (
                        @Search = ''
                        OR b.BookingReference LIKE @SearchPattern
                        OR u.FullName LIKE @SearchPattern
                        OR u.Email LIKE @SearchPattern
                        OR e.EventName LIKE @SearchPattern
                    )

                    AND (
                        @Status = ''
                        OR b.BookingStatus = @Status
                    )

                    AND (
                        @EventID = 0
                        OR e.EventID = @EventID
                    )

                    GROUP BY
                        b.BookingID,
                        b.BookingReference,
                        u.FullName,
                        u.Email,
                        e.EventID,
                        e.EventName,
                        b.BookingDate,
                        b.BookingStatus,
                        pay.PaymentStatus

                    ORDER BY b.BookingDate DESC;
                ";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@OrganizerID", organizerId);

                    cmd.Parameters.AddWithValue(
                        "@Search", model.Search.Trim());

                    cmd.Parameters.AddWithValue(
                        "@SearchPattern",
                        "%" + model.Search.Trim() + "%");

                    cmd.Parameters.AddWithValue(
                        "@Status", model.Status);

                    cmd.Parameters.AddWithValue(
                        "@EventID", model.EventID);

                    using (MySqlDataReader reader =
                        cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            OrganizerBookingItemViewModel item =
                                new OrganizerBookingItemViewModel();

                            item.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            item.BookingReference =
                                reader["BookingReference"].ToString();

                            item.CustomerName =
                                reader["CustomerName"].ToString();

                            item.CustomerEmail =
                                reader["CustomerEmail"].ToString();

                            item.EventName =
                                reader["EventName"].ToString();

                            item.BookingDate =
                                Convert.ToDateTime(reader["BookingDate"]);

                            item.BookingStatus =
                                reader["BookingStatus"].ToString();

                            item.TicketQuantity =
                                Convert.ToInt32(reader["TicketQuantity"]);

                            item.OrganizerSubtotal =
                                Convert.ToDecimal(reader["OrganizerSubtotal"]);

                            item.PaymentStatus =
                                reader["PaymentStatus"].ToString();

                            model.Bookings.Add(item);
                        }
                    }
                }
            }

            return model;
        }

        private void LoadEvents(
            OrganizerBookingViewModel model,
            int organizerId)
        {
            model.Events.Add(new SelectListItem
            {
                Text = "All Events",
                Value = "0"
            });

            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT EventID, EventName
                    FROM Events
                    WHERE OrganizerID = @OrganizerID
                    ORDER BY EventName;
                ";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@OrganizerID", organizerId);

                    using (MySqlDataReader reader =
                        cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Events.Add(new SelectListItem
                            {
                                Text = reader["EventName"].ToString(),
                                Value = reader["EventID"].ToString()
                            });
                        }
                    }
                }
            }
        }

        private void LoadStatuses(
            OrganizerBookingViewModel model)
        {
            model.BookingStatuses.Add(new SelectListItem
            {
                Text = "All Statuses",
                Value = ""
            });

            model.BookingStatuses.Add(new SelectListItem
            {
                Text = "Pending",
                Value = "PENDING"
            });

            model.BookingStatuses.Add(new SelectListItem
            {
                Text = "Confirmed",
                Value = "CONFIRMED"
            });

            model.BookingStatuses.Add(new SelectListItem
            {
                Text = "Cancelled",
                Value = "CANCELLED"
            });

            model.BookingStatuses.Add(new SelectListItem
            {
                Text = "Expired",
                Value = "EXPIRED"
            });
        }
    }
}
