using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using QRCoder;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class CustomerETicketService
    {
        // Generate e-tickets for one confirmed booking.
        public void EnsureETicketsIssued(int customerID, int bookingID)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (MySqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Confirm that this booking belongs to the customer
                        // and has been successfully confirmed.
                        string bookingSql = @"
                            SELECT BookingID
                            FROM bookings
                            WHERE BookingID = @BookingID
                              AND CustomerID = @CustomerID
                              AND BookingStatus = 'CONFIRMED'
                            FOR UPDATE";

                        using (MySqlCommand bookingCmd =
                            new MySqlCommand(bookingSql, con, transaction))
                        {
                            bookingCmd.Parameters.AddWithValue(
                                "@BookingID", bookingID);

                            bookingCmd.Parameters.AddWithValue(
                                "@CustomerID", customerID);

                            object result = bookingCmd.ExecuteScalar();

                            if (result == null)
                            {
                                transaction.Commit();
                                return;
                            }
                        }

                        // Lock the booking details while checking
                        // and issuing the individual e-tickets.
                        string detailsSql = @"
                            SELECT BookingDetailID, Quantity
                            FROM bookingdetails
                            WHERE BookingID = @BookingID
                            FOR UPDATE";

                        using (MySqlCommand detailsCmd =
                            new MySqlCommand(detailsSql, con, transaction))
                        {
                            detailsCmd.Parameters.AddWithValue(
                                "@BookingID", bookingID);

                            using (MySqlDataReader reader =
                                detailsCmd.ExecuteReader())
                            {
                                List<KeyValuePair<int, int>> details =
                                    new List<KeyValuePair<int, int>>();

                                while (reader.Read())
                                {
                                    details.Add(
                                        new KeyValuePair<int, int>(
                                            Convert.ToInt32(
                                                reader["BookingDetailID"]),
                                            Convert.ToInt32(
                                                reader["Quantity"])
                                        ));
                                }

                                reader.Close();

                                foreach (KeyValuePair<int, int> detail in details)
                                {
                                    int bookingDetailID = detail.Key;
                                    int purchasedQuantity = detail.Value;

                                    int existingTickets = 0;

                                    string countSql = @"
                                        SELECT COUNT(*)
                                        FROM etickets
                                        WHERE BookingDetailID = @BookingDetailID";

                                    using (MySqlCommand countCmd =
                                        new MySqlCommand(
                                            countSql, con, transaction))
                                    {
                                        countCmd.Parameters.AddWithValue(
                                            "@BookingDetailID",
                                            bookingDetailID);

                                        existingTickets = Convert.ToInt32(
                                            countCmd.ExecuteScalar());
                                    }

                                    int missingTickets =
                                        purchasedQuantity - existingTickets;

                                    if (missingTickets <= 0)
                                        continue;

                                    for (int i = 0; i < missingTickets; i++)
                                    {
                                        string ticketCode =
                                            "SE-" +
                                            Guid.NewGuid()
                                                .ToString("N")
                                                .Substring(0, 16)
                                                .ToUpperInvariant();

                                        string qrData =
                                            "STAREVENTS|TICKET|" + ticketCode;

                                        string insertSql = @"
                                            INSERT INTO etickets
                                            (
                                                BookingDetailID,
                                                TicketCode,
                                                QRCodeData,
                                                TicketStatus,
                                                IssuedAt
                                            )
                                            VALUES
                                            (
                                                @BookingDetailID,
                                                @TicketCode,
                                                @QRCodeData,
                                                'VALID',
                                                NOW()
                                            )";

                                        using (MySqlCommand insertCmd =
                                            new MySqlCommand(
                                                insertSql, con, transaction))
                                        {
                                            insertCmd.Parameters.AddWithValue(
                                                "@BookingDetailID",
                                                bookingDetailID);

                                            insertCmd.Parameters.AddWithValue(
                                                "@TicketCode", ticketCode);

                                            insertCmd.Parameters.AddWithValue(
                                                "@QRCodeData", qrData);

                                            insertCmd.ExecuteNonQuery();
                                        }
                                    }
                                }
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // Retry ticket generation for confirmed bookings.
        // This also handles a previous payment that succeeded
        // even if e-ticket generation was interrupted.
        public void EnsureAllConfirmedBookingsIssued(int customerID)
        {
            List<int> bookingIDs = new List<int>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT BookingID
                    FROM bookings
                    WHERE CustomerID = @CustomerID
                      AND BookingStatus = 'CONFIRMED'";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            bookingIDs.Add(
                                Convert.ToInt32(reader["BookingID"]));
                        }
                    }
                }
            }

            foreach (int bookingID in bookingIDs)
            {
                EnsureETicketsIssued(customerID, bookingID);
            }
        }

        // Retrieve all e-tickets belonging to the customer.
        public List<CustomerETicketViewModel> GetCustomerETickets(
            int customerID)
        {
            List<CustomerETicketViewModel> tickets =
                new List<CustomerETicketViewModel>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        et.ETicketID,
                        et.BookingDetailID,
                        et.TicketCode,
                        et.QRCodeData,
                        et.TicketStatus,
                        et.IssuedAt,
                        et.UsedAt,

                        b.BookingID,
                        b.BookingReference,

                        t.TicketType,

                        e.EventName,
                        e.EventDate,
                        e.StartTime,

                        v.VenueName,
                        v.Location AS VenueLocation

                    FROM etickets et

                    INNER JOIN bookingdetails bd
                        ON et.BookingDetailID = bd.BookingDetailID

                    INNER JOIN bookings b
                        ON bd.BookingID = b.BookingID

                    INNER JOIN tickets t
                        ON bd.TicketID = t.TicketID

                    INNER JOIN events e
                        ON t.EventID = e.EventID

                    INNER JOIN venues v
                        ON e.VenueID = v.VenueID

                    WHERE b.CustomerID = @CustomerID

                    ORDER BY et.IssuedAt DESC, et.ETicketID DESC";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerETicketViewModel ticket =
                                new CustomerETicketViewModel();

                            ticket.ETicketID =
                                Convert.ToInt32(reader["ETicketID"]);

                            ticket.BookingDetailID =
                                Convert.ToInt32(reader["BookingDetailID"]);

                            ticket.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            ticket.BookingReference =
                                reader["BookingReference"].ToString();

                            ticket.TicketCode =
                                reader["TicketCode"].ToString();

                            ticket.QRCodeData =
                                reader["QRCodeData"].ToString();

                            ticket.TicketType =
                                reader["TicketType"].ToString();

                            ticket.EventName =
                                reader["EventName"].ToString();

                            ticket.VenueName =
                                reader["VenueName"].ToString();

                            ticket.VenueLocation =
                                reader["VenueLocation"].ToString();

                            ticket.EventDate =
                                Convert.ToDateTime(reader["EventDate"]);

                            ticket.StartTime =
                                (TimeSpan)reader["StartTime"];

                            ticket.TicketStatus =
                                reader["TicketStatus"].ToString();

                            ticket.IssuedAt =
                                Convert.ToDateTime(reader["IssuedAt"]);

                            ticket.UsedAt =
                                reader["UsedAt"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["UsedAt"]);

                            ticket.QRCodeImageBase64 =
                                GenerateQRCodeBase64(ticket.QRCodeData);

                            tickets.Add(ticket);
                        }
                    }
                }
            }

            return tickets;
        }

        // Retrieve one e-ticket and verify customer ownership.
        public CustomerETicketViewModel GetETicketDetails(
            int customerID, int eTicketID)
        {
            CustomerETicketViewModel ticket = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        et.ETicketID,
                        et.BookingDetailID,
                        et.TicketCode,
                        et.QRCodeData,
                        et.TicketStatus,
                        et.IssuedAt,
                        et.UsedAt,

                        b.BookingID,
                        b.BookingReference,

                        t.TicketType,

                        e.EventName,
                        e.EventDate,
                        e.StartTime,

                        v.VenueName,
                        v.Location AS VenueLocation

                    FROM etickets et

                    INNER JOIN bookingdetails bd
                        ON et.BookingDetailID = bd.BookingDetailID

                    INNER JOIN bookings b
                        ON bd.BookingID = b.BookingID

                    INNER JOIN tickets t
                        ON bd.TicketID = t.TicketID

                    INNER JOIN events e
                        ON t.EventID = e.EventID

                    INNER JOIN venues v
                        ON e.VenueID = v.VenueID

                    WHERE et.ETicketID = @ETicketID
                      AND b.CustomerID = @CustomerID

                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@ETicketID", eTicketID);
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            ticket = new CustomerETicketViewModel
                            {
                                ETicketID =
                                    Convert.ToInt32(reader["ETicketID"]),

                                BookingDetailID =
                                    Convert.ToInt32(reader["BookingDetailID"]),

                                BookingID =
                                    Convert.ToInt32(reader["BookingID"]),

                                BookingReference =
                                    reader["BookingReference"].ToString(),

                                TicketCode =
                                    reader["TicketCode"].ToString(),

                                QRCodeData =
                                    reader["QRCodeData"].ToString(),

                                TicketType =
                                    reader["TicketType"].ToString(),

                                EventName =
                                    reader["EventName"].ToString(),

                                VenueName =
                                    reader["VenueName"].ToString(),

                                VenueLocation =
                                    reader["VenueLocation"].ToString(),

                                EventDate =
                                    Convert.ToDateTime(reader["EventDate"]),

                                StartTime =
                                    (TimeSpan)reader["StartTime"],

                                TicketStatus =
                                    reader["TicketStatus"].ToString(),

                                IssuedAt =
                                    Convert.ToDateTime(reader["IssuedAt"]),

                                UsedAt =
                                    reader["UsedAt"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["UsedAt"])
                            };

                            ticket.QRCodeImageBase64 =
                                GenerateQRCodeBase64(ticket.QRCodeData);
                        }
                    }
                }
            }

            return ticket;
        }

        // Generate a PNG QR image and return it as Base64.
        private string GenerateQRCodeBase64(string qrData)
        {
            using (QRCodeGenerator generator = new QRCodeGenerator())
            using (QRCodeData data = generator.CreateQrCode(
                qrData,
                QRCodeGenerator.ECCLevel.Q))
            {
                PngByteQRCode qrCode = new PngByteQRCode(data);

                byte[] imageBytes = qrCode.GetGraphic(10);

                return Convert.ToBase64String(imageBytes);
            }
        }
    }
}