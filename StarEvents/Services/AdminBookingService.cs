
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminBookingService
    {
        // ============================================
        // GET ALL BOOKINGS
        // ============================================
        public List<ManageBookingViewModel> GetBookings(
            string searchTerm = "",
            string status = "")
        {
            List<ManageBookingViewModel> bookings =
                new List<ManageBookingViewModel>();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT
                        b.BookingID,
                        b.BookingReference,
                        b.CustomerID,
                        u.FullName AS CustomerName,
                        u.Email AS CustomerEmail,
                        b.BookingDate,
                        b.TotalAmount,
                        b.DiscountAmount,
                        b.FinalAmount,
                        b.BookingStatus,

                        p.PaymentStatus,
                        p.PaymentMethod,
                        p.TransactionReference

                    FROM Bookings b

                    INNER JOIN Customers c
                        ON b.CustomerID = c.CustomerID

                    INNER JOIN Users u
                        ON c.UserID = u.UserID

                    LEFT JOIN Payments p
                        ON p.PaymentID = (
                            SELECT MAX(p2.PaymentID)
                            FROM Payments p2
                            WHERE p2.BookingID = b.BookingID
                        )

                    WHERE
                        (
                            @SearchTerm = ''
                            OR b.BookingReference LIKE @SearchPattern
                            OR u.FullName LIKE @SearchPattern
                            OR u.Email LIKE @SearchPattern
                        )

                    AND
                        (
                            @Status = ''
                            OR b.BookingStatus = @Status
                        )

                    ORDER BY b.BookingDate DESC;";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@SearchTerm", searchTerm ?? "");

                    command.Parameters.AddWithValue(
                        "@SearchPattern", "%" + (searchTerm ?? "") + "%");

                    command.Parameters.AddWithValue(
                        "@Status", status ?? "");

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ManageBookingViewModel booking =
                                new ManageBookingViewModel();

                            booking.BookingID =
                                reader["BookingID"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["BookingID"]);

                            booking.BookingReference =
                                reader["BookingReference"] == DBNull.Value
                                ? "-"
                                : Convert.ToString(reader["BookingReference"]);

                            booking.CustomerID =
                                reader["CustomerID"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["CustomerID"]);

                            booking.CustomerName =
                                reader["CustomerName"] == DBNull.Value
                                ? "-"
                                : Convert.ToString(reader["CustomerName"]);

                            booking.CustomerEmail =
                                reader["CustomerEmail"] == DBNull.Value
                                ? "-"
                                : Convert.ToString(reader["CustomerEmail"]);

                            booking.BookingDate =
                                reader["BookingDate"] == DBNull.Value
                                ? DateTime.MinValue
                                : Convert.ToDateTime(reader["BookingDate"]);

                            booking.TotalAmount =
                                reader["TotalAmount"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["TotalAmount"]);

                            booking.DiscountAmount =
                                reader["DiscountAmount"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["DiscountAmount"]);

                            booking.FinalAmount =
                                reader["FinalAmount"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["FinalAmount"]);

                            booking.BookingStatus =
                                reader["BookingStatus"] == DBNull.Value
                                ? "UNKNOWN"
                                : Convert.ToString(reader["BookingStatus"]);

                            booking.PaymentStatus =
                                reader["PaymentStatus"] == DBNull.Value
                                ? "NOT PAID"
                                : Convert.ToString(reader["PaymentStatus"]);

                            booking.PaymentMethod =
                                reader["PaymentMethod"] == DBNull.Value
                                ? "-"
                                : Convert.ToString(reader["PaymentMethod"]);

                            booking.TransactionReference =
                                reader["TransactionReference"] == DBNull.Value
                                ? "-"
                                : Convert.ToString(reader["TransactionReference"]);

                            booking.Tickets =
                                new List<BookingTicketViewModel>();

                            bookings.Add(booking);
                        }
                    }
                }

                // Load ticket details after closing the first reader.
                foreach (ManageBookingViewModel booking in bookings)
                {
                    booking.Tickets = GetBookingTickets(
                        connection, booking.BookingID);
                }
            }

            return bookings;
        }


        // ============================================
        // GET TICKET DETAILS FOR A BOOKING
        // ============================================
        private List<BookingTicketViewModel> GetBookingTickets(
            MySqlConnection connection,
            int bookingID)
        {
            List<BookingTicketViewModel> tickets =
                new List<BookingTicketViewModel>();

            string query = @"
                SELECT
                    t.TicketID,
                    t.TicketType,
                    e.EventName,
                    bd.Quantity,
                    bd.UnitPrice,
                    bd.SubTotal

                FROM BookingDetails bd

                INNER JOIN Tickets t
                    ON bd.TicketID = t.TicketID

                INNER JOIN Events e
                    ON t.EventID = e.EventID

                WHERE bd.BookingID = @BookingID;";

            using (MySqlCommand command =
                new MySqlCommand(query, connection))
            {
                command.Parameters.AddWithValue(
                    "@BookingID", bookingID);

                using (MySqlDataReader reader =
                    command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        BookingTicketViewModel ticket =
                            new BookingTicketViewModel();

                        ticket.TicketID =
                            reader["TicketID"] == DBNull.Value
                            ? 0
                            : Convert.ToInt32(reader["TicketID"]);

                        ticket.TicketType =
                            reader["TicketType"] == DBNull.Value
                            ? "-"
                            : Convert.ToString(reader["TicketType"]);

                        ticket.EventName =
                            reader["EventName"] == DBNull.Value
                            ? "-"
                            : Convert.ToString(reader["EventName"]);

                        ticket.Quantity =
                            reader["Quantity"] == DBNull.Value
                            ? 0
                            : Convert.ToInt32(reader["Quantity"]);

                        ticket.UnitPrice =
                            reader["UnitPrice"] == DBNull.Value
                            ? 0
                            : Convert.ToDecimal(reader["UnitPrice"]);

                        ticket.SubTotal =
                            reader["SubTotal"] == DBNull.Value
                            ? 0
                            : Convert.ToDecimal(reader["SubTotal"]);

                        tickets.Add(ticket);
                    }
                }
            }

            return tickets;
        }


        // ============================================
        // GET BOOKING STATISTICS
        // ============================================
        public BookingStatisticsViewModel GetStatistics()
        {
            BookingStatisticsViewModel statistics =
                new BookingStatisticsViewModel();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT
                        COUNT(*) AS TotalBookings,

                        COALESCE(SUM(
                            CASE
                                WHEN BookingStatus = 'PENDING'
                                THEN 1 ELSE 0
                            END
                        ), 0) AS PendingBookings,

                        COALESCE(SUM(
                            CASE
                                WHEN BookingStatus = 'CONFIRMED'
                                THEN 1 ELSE 0
                            END
                        ), 0) AS ConfirmedBookings,

                        COALESCE(SUM(
                            CASE
                                WHEN BookingStatus = 'CANCELLED'
                                THEN 1 ELSE 0
                            END
                        ), 0) AS CancelledBookings,

                        COALESCE(SUM(
                            CASE
                                WHEN BookingStatus = 'EXPIRED'
                                THEN 1 ELSE 0
                            END
                        ), 0) AS ExpiredBookings,

                        COALESCE(SUM(
                            CASE
                                WHEN BookingStatus = 'CONFIRMED'
                                THEN FinalAmount ELSE 0
                            END
                        ), 0) AS TotalRevenue

                    FROM Bookings;";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            statistics.TotalBookings =
                                Convert.ToInt32(reader["TotalBookings"]);

                            statistics.PendingBookings =
                                Convert.ToInt32(reader["PendingBookings"]);

                            statistics.ConfirmedBookings =
                                Convert.ToInt32(reader["ConfirmedBookings"]);

                            statistics.CancelledBookings =
                                Convert.ToInt32(reader["CancelledBookings"]);

                            statistics.ExpiredBookings =
                                Convert.ToInt32(reader["ExpiredBookings"]);

                            statistics.TotalRevenue =
                                reader["TotalRevenue"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["TotalRevenue"]);
                        }
                    }
                }
            }

            return statistics;
        }


        // ============================================
        // UPDATE BOOKING STATUS
        // ============================================
        public bool UpdateBookingStatus(
            int bookingID,
            string status)
        {
            string[] allowedStatuses =
            {
                "PENDING",
                "CONFIRMED",
                "CANCELLED",
                "EXPIRED"
            };

            if (Array.IndexOf(allowedStatuses, status) < 0)
            {
                return false;
            }

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    UPDATE Bookings
                    SET BookingStatus = @Status
                    WHERE BookingID = @BookingID;";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@Status", status);

                    command.Parameters.AddWithValue(
                        "@BookingID", bookingID);

                    return command.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}
