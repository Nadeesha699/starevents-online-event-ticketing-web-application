
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Models;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class CustomerBookingHistoryService
    {
        // =========================================
        // GET CUSTOMER BOOKING HISTORY
        // =========================================

        public CustomerBookingHistoryListViewModel GetBookings(
            int customerID,
            string searchTerm,
            string statusFilter)
        {
            CustomerBookingHistoryListViewModel model =
                new CustomerBookingHistoryListViewModel();

            model.SearchTerm = searchTerm;
            model.StatusFilter = statusFilter;

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT
                        b.BookingID,
                        b.BookingReference,
                        b.BookingDate,
                        b.TotalAmount,
                        b.DiscountAmount,
                        b.FinalAmount,
                        b.BookingStatus,

                        (
                            SELECT e.EventName
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EventName,

                        (
                            SELECT e.EventDate
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EventDate,

                        (
                            SELECT e.StartTime
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS StartTime,

                        (
                            SELECT e.EndTime
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EndTime,

                        (
                            SELECT v.VenueName
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            INNER JOIN venues v ON e.VenueID = v.VenueID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS VenueName,

                        (
                            SELECT v.Location
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            INNER JOIN venues v ON e.VenueID = v.VenueID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS Location,

                        COALESCE((
                            SELECT SUM(bd.Quantity)
                            FROM bookingdetails bd
                            WHERE bd.BookingID = b.BookingID
                        ), 0) AS TicketQuantity,

                        (
                            SELECT COUNT(*)
                            FROM payments p
                            WHERE p.BookingID = b.BookingID
                        ) AS PaymentCount,

                        (
                            SELECT p.PaymentStatus
                            FROM payments p
                            WHERE p.BookingID = b.BookingID
                            ORDER BY p.CreatedAt DESC, p.PaymentID DESC
                            LIMIT 1
                        ) AS LatestPaymentStatus

                    FROM bookings b
                    WHERE b.CustomerID = @CustomerID

                    AND (
                        @SearchTerm = ''
                        OR b.BookingReference LIKE @SearchPattern
                        OR EXISTS (
                            SELECT 1
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            AND e.EventName LIKE @SearchPattern
                        )
                    )

                    AND (
                        @StatusFilter = ''
                        OR b.BookingStatus = @StatusFilter
                    )

                    ORDER BY b.BookingDate DESC, b.BookingID DESC";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@CustomerID", customerID);

                    command.Parameters.AddWithValue(
                        "@SearchTerm",
                        string.IsNullOrWhiteSpace(searchTerm)
                            ? ""
                            : searchTerm.Trim());

                    command.Parameters.AddWithValue(
                        "@SearchPattern",
                        "%" + (searchTerm ?? "").Trim() + "%");

                    command.Parameters.AddWithValue(
                        "@StatusFilter",
                        string.IsNullOrWhiteSpace(statusFilter)
                            ? ""
                            : statusFilter.Trim().ToUpperInvariant());

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerBookingHistoryViewModel booking =
                                new CustomerBookingHistoryViewModel();

                            booking.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            booking.BookingReference =
                                reader["BookingReference"].ToString();

                            booking.BookingDate =
                                Convert.ToDateTime(reader["BookingDate"]);

                            booking.TotalAmount =
                                Convert.ToDecimal(reader["TotalAmount"]);

                            booking.DiscountAmount =
                                Convert.ToDecimal(reader["DiscountAmount"]);

                            booking.FinalAmount =
                                Convert.ToDecimal(reader["FinalAmount"]);

                            booking.BookingStatus =
                                reader["BookingStatus"].ToString();

                            booking.EventName =
                                reader["EventName"] == DBNull.Value
                                    ? "Event information unavailable"
                                    : reader["EventName"].ToString();

                            booking.EventDate =
                                reader["EventDate"] == DBNull.Value
                                    ? DateTime.MinValue
                                    : Convert.ToDateTime(reader["EventDate"]);

                            booking.StartTime =
                                reader["StartTime"] == DBNull.Value
                                    ? ""
                                    : reader["StartTime"].ToString();

                            booking.EndTime =
                                reader["EndTime"] == DBNull.Value
                                    ? ""
                                    : reader["EndTime"].ToString();

                            booking.VenueName =
                                reader["VenueName"] == DBNull.Value
                                    ? ""
                                    : reader["VenueName"].ToString();

                            booking.Location =
                                reader["Location"] == DBNull.Value
                                    ? ""
                                    : reader["Location"].ToString();

                            booking.TicketQuantity =
                                Convert.ToInt32(reader["TicketQuantity"]);

                            booking.PaymentCount =
                                Convert.ToInt32(reader["PaymentCount"]);

                            booking.LatestPaymentStatus =
                                reader["LatestPaymentStatus"] == DBNull.Value
                                    ? "NO PAYMENT"
                                    : reader["LatestPaymentStatus"].ToString();

                            model.Bookings.Add(booking);
                        }
                    }
                }
            }

            return model;
        }


        // =========================================
        // GET BOOKING DETAILS
        // =========================================

        public CustomerBookingDetailsViewModel GetBookingDetails(
            int customerID,
            int bookingID)
        {
            CustomerBookingDetailsViewModel model = null;

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                // BOOKING INFORMATION

                string bookingQuery = @"
                    SELECT
                        b.BookingID,
                        b.BookingReference,
                        b.BookingDate,
                        b.TotalAmount,
                        b.DiscountAmount,
                        b.FinalAmount,
                        b.BookingStatus,
                        d.DiscountCode,

                        (
                            SELECT e.EventName
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EventName,

                        (
                            SELECT e.EventDate
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EventDate,

                        (
                            SELECT e.StartTime
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS StartTime,

                        (
                            SELECT e.EndTime
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EndTime,

                        (
                            SELECT v.VenueName
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            INNER JOIN venues v ON e.VenueID = v.VenueID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS VenueName,

                        (
                            SELECT v.Location
                            FROM bookingdetails bd
                            INNER JOIN tickets t ON bd.TicketID = t.TicketID
                            INNER JOIN events e ON t.EventID = e.EventID
                            INNER JOIN venues v ON e.VenueID = v.VenueID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS Location,

                        COALESCE((
                            SELECT SUM(bd.Quantity)
                            FROM bookingdetails bd
                            WHERE bd.BookingID = b.BookingID
                        ), 0) AS TicketQuantity,

                        (
                            SELECT COUNT(*)
                            FROM payments p
                            WHERE p.BookingID = b.BookingID
                        ) AS PaymentCount,

                        (
                            SELECT p.PaymentStatus
                            FROM payments p
                            WHERE p.BookingID = b.BookingID
                            ORDER BY p.CreatedAt DESC, p.PaymentID DESC
                            LIMIT 1
                        ) AS LatestPaymentStatus

                    FROM bookings b
                    LEFT JOIN discounts d ON b.DiscountID = d.DiscountID
                    WHERE b.BookingID = @BookingID
                    AND b.CustomerID = @CustomerID
                    LIMIT 1";

                using (MySqlCommand command =
                    new MySqlCommand(bookingQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@BookingID", bookingID);

                    command.Parameters.AddWithValue(
                        "@CustomerID", customerID);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            CustomerBookingHistoryViewModel booking =
                                new CustomerBookingHistoryViewModel();

                            booking.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            booking.BookingReference =
                                reader["BookingReference"].ToString();

                            booking.BookingDate =
                                Convert.ToDateTime(reader["BookingDate"]);

                            booking.TotalAmount =
                                Convert.ToDecimal(reader["TotalAmount"]);

                            booking.DiscountAmount =
                                Convert.ToDecimal(reader["DiscountAmount"]);

                            booking.FinalAmount =
                                Convert.ToDecimal(reader["FinalAmount"]);

                            booking.BookingStatus =
                                reader["BookingStatus"].ToString();

                            booking.EventName =
                                reader["EventName"] == DBNull.Value
                                    ? "Event information unavailable"
                                    : reader["EventName"].ToString();

                            booking.EventDate =
                                reader["EventDate"] == DBNull.Value
                                    ? DateTime.MinValue
                                    : Convert.ToDateTime(reader["EventDate"]);

                            booking.StartTime =
                                reader["StartTime"] == DBNull.Value
                                    ? ""
                                    : reader["StartTime"].ToString();

                            booking.EndTime =
                                reader["EndTime"] == DBNull.Value
                                    ? ""
                                    : reader["EndTime"].ToString();

                            booking.VenueName =
                                reader["VenueName"] == DBNull.Value
                                    ? ""
                                    : reader["VenueName"].ToString();

                            booking.Location =
                                reader["Location"] == DBNull.Value
                                    ? ""
                                    : reader["Location"].ToString();

                            booking.TicketQuantity =
                                Convert.ToInt32(reader["TicketQuantity"]);

                            booking.PaymentCount =
                                Convert.ToInt32(reader["PaymentCount"]);

                            booking.LatestPaymentStatus =
                                reader["LatestPaymentStatus"] == DBNull.Value
                                    ? "NO PAYMENT"
                                    : reader["LatestPaymentStatus"].ToString();

                            model = new CustomerBookingDetailsViewModel();

                            model.Booking = booking;

                            model.DiscountCode =
                                reader["DiscountCode"] == DBNull.Value
                                    ? ""
                                    : reader["DiscountCode"].ToString();
                        }
                    }
                }

                if (model == null)
                {
                    return null;
                }


                // BOOKING TICKET ITEMS

                string itemQuery = @"
                    SELECT
                        bd.BookingDetailID,
                        e.EventName,
                        t.TicketType,
                        bd.Quantity,
                        bd.UnitPrice,
                        bd.SubTotal
                    FROM bookingdetails bd
                    INNER JOIN tickets t ON bd.TicketID = t.TicketID
                    INNER JOIN events e ON t.EventID = e.EventID
                    INNER JOIN bookings b ON bd.BookingID = b.BookingID
                    WHERE bd.BookingID = @BookingID
                    AND b.CustomerID = @CustomerID
                    ORDER BY bd.BookingDetailID";

                using (MySqlCommand command =
                    new MySqlCommand(itemQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@BookingID", bookingID);

                    command.Parameters.AddWithValue(
                        "@CustomerID", customerID);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Items.Add(
                                new CustomerBookingItemViewModel
                                {
                                    BookingDetailID =
                                        Convert.ToInt32(reader["BookingDetailID"]),

                                    EventName = reader["EventName"].ToString(),

                                    TicketType = reader["TicketType"].ToString(),

                                    Quantity =
                                        Convert.ToInt32(reader["Quantity"]),

                                    UnitPrice =
                                        Convert.ToDecimal(reader["UnitPrice"]),

                                    SubTotal =
                                        Convert.ToDecimal(reader["SubTotal"])
                                });
                        }
                    }
                }


                // PAYMENT HISTORY FOR THIS BOOKING

                string paymentQuery = @"
                    SELECT
                        PaymentID,
                        TransactionReference,
                        PaymentMethod,
                        PaymentStatus,
                        PaymentAmount,
                        CreatedAt,
                        PaidAt
                    FROM payments
                    WHERE BookingID = @BookingID
                    ORDER BY CreatedAt DESC, PaymentID DESC";

                using (MySqlCommand command =
                    new MySqlCommand(paymentQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@BookingID", bookingID);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Payments.Add(
                                new CustomerBookingPaymentViewModel
                                {
                                    PaymentID =
                                        Convert.ToInt32(reader["PaymentID"]),

                                    TransactionReference =
                                        reader["TransactionReference"] == DBNull.Value
                                            ? ""
                                            : reader["TransactionReference"].ToString(),

                                    PaymentMethod =
                                        reader["PaymentMethod"].ToString(),

                                    PaymentStatus =
                                        reader["PaymentStatus"].ToString(),

                                    PaymentAmount =
                                        Convert.ToDecimal(reader["PaymentAmount"]),

                                    CreatedAt =
                                        Convert.ToDateTime(reader["CreatedAt"]),

                                    PaidAt =
                                        reader["PaidAt"] == DBNull.Value
                                            ? (DateTime?)null
                                            : Convert.ToDateTime(reader["PaidAt"])
                                });
                        }
                    }
                }
            }

            return model;
        }


        // =========================================
        // CANCEL PENDING BOOKING
        // =========================================

        public bool CancelPendingBooking(
            int customerID,
            int bookingID,
            out string message)
        {
            message = "";

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                using (MySqlTransaction transaction =
                    connection.BeginTransaction())
                {
                    try
                    {
                        // LOCK THE CUSTOMER'S BOOKING

                        string lockQuery = @"
                            SELECT BookingStatus
                            FROM bookings
                            WHERE BookingID = @BookingID
                            AND CustomerID = @CustomerID
                            FOR UPDATE";

                        string bookingStatus = null;

                        using (MySqlCommand command =
                            new MySqlCommand(lockQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue(
                                "@BookingID", bookingID);

                            command.Parameters.AddWithValue(
                                "@CustomerID", customerID);

                            object result = command.ExecuteScalar();

                            if (result != null && result != DBNull.Value)
                            {
                                bookingStatus = result.ToString();
                            }
                        }

                        if (bookingStatus == null)
                        {
                            transaction.Rollback();

                            message = "Booking could not be found.";
                            return false;
                        }

                        if (!bookingStatus.Equals(
                            "PENDING",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            transaction.Rollback();

                            message =
                                "Only pending bookings can currently be cancelled. Please contact support for confirmed bookings.";

                            return false;
                        }


                        // DO NOT CANCEL A BOOKING WITH A SUCCESSFUL PAYMENT

                        string paymentQuery = @"
                            SELECT COUNT(*)
                            FROM payments
                            WHERE BookingID = @BookingID
                            AND PaymentStatus = 'SUCCESS'";

                        using (MySqlCommand command =
                            new MySqlCommand(paymentQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue(
                                "@BookingID", bookingID);

                            int successfulPayments =
                                Convert.ToInt32(command.ExecuteScalar());

                            if (successfulPayments > 0)
                            {
                                transaction.Rollback();

                                message =
                                    "This booking has a successful payment and cannot be cancelled automatically.";

                                return false;
                            }
                        }


                        // UPDATE BOOKING STATUS

                        string updateQuery = @"
                            UPDATE bookings
                            SET BookingStatus = 'CANCELLED'
                            WHERE BookingID = @BookingID
                            AND CustomerID = @CustomerID
                            AND BookingStatus = 'PENDING'";

                        using (MySqlCommand command =
                            new MySqlCommand(updateQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue(
                                "@BookingID", bookingID);

                            command.Parameters.AddWithValue(
                                "@CustomerID", customerID);

                            int affected = command.ExecuteNonQuery();

                            if (affected != 1)
                            {
                                throw new Exception(
                                    "Booking cancellation could not be completed.");
                            }
                        }

                        transaction.Commit();

                        message = "Your pending booking has been cancelled successfully.";
                        return true;
                    }
                    catch (Exception)
                    {
                        try
                        {
                            transaction.Rollback();
                        }
                        catch
                        {
                            // Transaction may already be rolled back.
                        }

                        message =
                            "Unable to cancel this booking. Please try again.";

                        return false;
                    }
                }
            }
        }
    }
}
