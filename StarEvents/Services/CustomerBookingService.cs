
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class CustomerBookingService
    {
        public CustomerTicketSelectionViewModel GetTicketSelection(int eventID)
        {
            var model = new CustomerTicketSelectionViewModel();

            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string eventSql = @"
                    SELECT e.EventID, e.EventName, e.EventDate,
                           v.VenueName
                    FROM events e
                    INNER JOIN venues v ON e.VenueID = v.VenueID
                    WHERE e.EventID = @EventID
                      AND e.EventStatus = 'PUBLISHED'
                      AND e.EventDate >= CURDATE()
                      AND v.IsActive = 1";

                using (var cmd = new MySqlCommand(eventSql, con))
                {
                    cmd.Parameters.AddWithValue("@EventID", eventID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        model.EventID = Convert.ToInt32(reader["EventID"]);
                        model.EventName = reader["EventName"].ToString();
                        model.EventDate = Convert.ToDateTime(reader["EventDate"]);
                        model.VenueName = reader["VenueName"].ToString();
                    }
                }

                string ticketSql = @"
                    SELECT TicketID, TicketType, Description,
                           TicketPrice, TotalQuantity, SoldQuantity
                    FROM tickets
                    WHERE EventID = @EventID
                      AND IsActive = 1
                      AND TotalQuantity > SoldQuantity
                    ORDER BY TicketPrice ASC";

                using (var cmd = new MySqlCommand(ticketSql, con))
                {
                    cmd.Parameters.AddWithValue("@EventID", eventID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Tickets.Add(new CustomerTicketOptionViewModel
                            {
                                TicketID = Convert.ToInt32(reader["TicketID"]),
                                TicketType = reader["TicketType"].ToString(),
                                Description = reader["Description"] == DBNull.Value
                                    ? ""
                                    : reader["Description"].ToString(),
                                TicketPrice = Convert.ToDecimal(reader["TicketPrice"]),
                                TotalQuantity = Convert.ToInt32(reader["TotalQuantity"]),
                                SoldQuantity = Convert.ToInt32(reader["SoldQuantity"])
                            });
                        }
                    }
                }
            }

            return model;
        }

        public int CreatePendingBooking(
            int customerID,
            int eventID,
            Dictionary<int, int> selections)
        {
            if (selections == null || selections.Count == 0)
                throw new Exception("Please select at least one ticket.");

            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        decimal totalAmount = 0;
                        var bookingItems = new List<CustomerCheckoutItemViewModel>();

                        string eventSql = @"
                            SELECT EventID
                            FROM events
                            WHERE EventID = @EventID
                              AND EventStatus = 'PUBLISHED'
                              AND EventDate >= CURDATE()
                            FOR UPDATE";

                        using (var cmd = new MySqlCommand(eventSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@EventID", eventID);

                            if (cmd.ExecuteScalar() == null)
                                throw new Exception("This event is no longer available.");
                        }

                        foreach (var selection in selections)
                        {
                            int ticketID = selection.Key;
                            int quantity = selection.Value;

                            if (quantity <= 0)
                                continue;

                            if (quantity > 10)
                                throw new Exception("You can select a maximum of 10 tickets per ticket type.");

                            string ticketSql = @"
                                SELECT TicketID, TicketType, TicketPrice,
                                       TotalQuantity, SoldQuantity
                                FROM tickets
                                WHERE TicketID = @TicketID
                                  AND EventID = @EventID
                                  AND IsActive = 1
                                FOR UPDATE";

                            using (var cmd = new MySqlCommand(ticketSql, con, transaction))
                            {
                                cmd.Parameters.AddWithValue("@TicketID", ticketID);
                                cmd.Parameters.AddWithValue("@EventID", eventID);

                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (!reader.Read())
                                        throw new Exception("A selected ticket type is unavailable.");

                                    int total = Convert.ToInt32(reader["TotalQuantity"]);
                                    int sold = Convert.ToInt32(reader["SoldQuantity"]);

                                    if (quantity > total - sold)
                                        throw new Exception("Not enough tickets are available for " +
                                                            reader["TicketType"] + ".");

                                    decimal price = Convert.ToDecimal(reader["TicketPrice"]);
                                    decimal subTotal = price * quantity;

                                    totalAmount += subTotal;

                                    bookingItems.Add(new CustomerCheckoutItemViewModel
                                    {
                                        TicketID = ticketID,
                                        TicketType = reader["TicketType"].ToString(),
                                        Quantity = quantity,
                                        UnitPrice = price,
                                        SubTotal = subTotal
                                    });
                                }
                            }
                        }

                        if (bookingItems.Count == 0)
                            throw new Exception("Please select at least one ticket.");

                        string reference = "SE-" +
                            Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper();

                        string bookingSql = @"
                            INSERT INTO bookings
                            (BookingReference, CustomerID, DiscountID,
                             TotalAmount, DiscountAmount, FinalAmount, BookingStatus)
                            VALUES
                            (@Reference, @CustomerID, NULL,
                             @Total, 0, @Final, 'PENDING')";

                        int bookingID;

                        using (var cmd = new MySqlCommand(bookingSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Reference", reference);
                            cmd.Parameters.AddWithValue("@CustomerID", customerID);
                            cmd.Parameters.AddWithValue("@Total", totalAmount);
                            cmd.Parameters.AddWithValue("@Final", totalAmount);

                            cmd.ExecuteNonQuery();
                            bookingID = Convert.ToInt32(cmd.LastInsertedId);
                        }

                        string detailSql = @"
                            INSERT INTO bookingdetails
                            (BookingID, TicketID, Quantity, UnitPrice, SubTotal)
                            VALUES
                            (@BookingID, @TicketID, @Quantity, @UnitPrice, @SubTotal)";

                        foreach (var item in bookingItems)
                        {
                            using (var cmd = new MySqlCommand(detailSql, con, transaction))
                            {
                                cmd.Parameters.AddWithValue("@BookingID", bookingID);
                                cmd.Parameters.AddWithValue("@TicketID", item.TicketID);
                                cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                                cmd.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                                cmd.Parameters.AddWithValue("@SubTotal", item.SubTotal);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return bookingID;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public CustomerCheckoutViewModel GetCheckout(int bookingID, int customerID)
        {
            var model = new CustomerCheckoutViewModel();

            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string bookingSql = @"
                    SELECT b.BookingID, b.BookingReference,
                           b.TotalAmount, b.DiscountAmount,
                           b.FinalAmount, b.BookingStatus,
                           b.DiscountID,
                           e.EventName, e.EventDate, v.VenueName
                    FROM bookings b
                    INNER JOIN bookingdetails bd ON b.BookingID = bd.BookingID
                    INNER JOIN tickets t ON bd.TicketID = t.TicketID
                    INNER JOIN events e ON t.EventID = e.EventID
                    INNER JOIN venues v ON e.VenueID = v.VenueID
                    WHERE b.BookingID = @BookingID
                      AND b.CustomerID = @CustomerID
                    LIMIT 1";

                using (var cmd = new MySqlCommand(bookingSql, con))
                {
                    cmd.Parameters.AddWithValue("@BookingID", bookingID);
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        model.BookingID = Convert.ToInt32(reader["BookingID"]);
                        model.BookingReference = reader["BookingReference"].ToString();
                        model.TotalAmount = Convert.ToDecimal(reader["TotalAmount"]);
                        model.DiscountAmount = Convert.ToDecimal(reader["DiscountAmount"]);
                        model.FinalAmount = Convert.ToDecimal(reader["FinalAmount"]);
                        model.BookingStatus = reader["BookingStatus"].ToString();
                        model.DiscountID = reader["DiscountID"] == DBNull.Value
                            ? (int?)null
                            : Convert.ToInt32(reader["DiscountID"]);
                        model.EventName = reader["EventName"].ToString();
                        model.EventDate = Convert.ToDateTime(reader["EventDate"]);
                        model.VenueName = reader["VenueName"].ToString();
                    }
                }

                string detailSql = @"
                    SELECT t.TicketID, t.TicketType,
                           bd.Quantity, bd.UnitPrice, bd.SubTotal
                    FROM bookingdetails bd
                    INNER JOIN tickets t ON bd.TicketID = t.TicketID
                    WHERE bd.BookingID = @BookingID";

                using (var cmd = new MySqlCommand(detailSql, con))
                {
                    cmd.Parameters.AddWithValue("@BookingID", bookingID);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Items.Add(new CustomerCheckoutItemViewModel
                            {
                                TicketID = Convert.ToInt32(reader["TicketID"]),
                                TicketType = reader["TicketType"].ToString(),
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                UnitPrice = Convert.ToDecimal(reader["UnitPrice"]),
                                SubTotal = Convert.ToDecimal(reader["SubTotal"])
                            });
                        }
                    }
                }
            }

            return model;
        }

        public void ApplyDiscount(int bookingID, int customerID, string discountCode)
        {
            if (string.IsNullOrWhiteSpace(discountCode))
                throw new Exception("Please enter a discount code.");

            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        decimal total;

                        string bookingSql = @"
                            SELECT TotalAmount
                            FROM bookings
                            WHERE BookingID = @BookingID
                              AND CustomerID = @CustomerID
                              AND BookingStatus = 'PENDING'
                            FOR UPDATE";

                        using (var cmd = new MySqlCommand(bookingSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@BookingID", bookingID);
                            cmd.Parameters.AddWithValue("@CustomerID", customerID);

                            object result = cmd.ExecuteScalar();

                            if (result == null)
                                throw new Exception("Pending booking not found.");

                            total = Convert.ToDecimal(result);
                        }

                        string discountSql = @"
                            SELECT DiscountID, DiscountType, DiscountValue,
                                   MaxUses, UsedCount
                            FROM discounts
                            WHERE DiscountCode = @Code
                              AND IsActive = 1
                              AND StartDate <= NOW()
                              AND EndDate >= NOW()
                            FOR UPDATE";

                        int discountID;
                        decimal discountValue;
                        string discountType;
                        int usedCount;
                        int? maxUses;

                        using (var cmd = new MySqlCommand(discountSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Code", discountCode.Trim());

                            using (var reader = cmd.ExecuteReader())
                            {
                                if (!reader.Read())
                                    throw new Exception("Invalid or expired discount code.");

                                discountID = Convert.ToInt32(reader["DiscountID"]);
                                discountType = reader["DiscountType"].ToString();
                                discountValue = Convert.ToDecimal(reader["DiscountValue"]);
                                usedCount = Convert.ToInt32(reader["UsedCount"]);
                                maxUses = reader["MaxUses"] == DBNull.Value
                                    ? (int?)null
                                    : Convert.ToInt32(reader["MaxUses"]);
                            }
                        }

                        if (maxUses.HasValue && usedCount >= maxUses.Value)
                            throw new Exception("This discount code has reached its usage limit.");

                        decimal discountAmount;

                        if (discountType == "PERCENTAGE")
                            discountAmount = total * discountValue / 100m;
                        else
                            discountAmount = discountValue;

                        if (discountAmount > total)
                            discountAmount = total;

                        if (discountAmount < 0)
                            discountAmount = 0;

                        string updateSql = @"
                            UPDATE bookings
                            SET DiscountID = @DiscountID,
                                DiscountAmount = @DiscountAmount,
                                FinalAmount = @FinalAmount
                            WHERE BookingID = @BookingID
                              AND CustomerID = @CustomerID";

                        using (var cmd = new MySqlCommand(updateSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DiscountID", discountID);
                            cmd.Parameters.AddWithValue("@DiscountAmount", discountAmount);
                            cmd.Parameters.AddWithValue("@FinalAmount", total - discountAmount);
                            cmd.Parameters.AddWithValue("@BookingID", bookingID);
                            cmd.Parameters.AddWithValue("@CustomerID", customerID);
                            cmd.ExecuteNonQuery();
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

        public CustomerPaymentResultViewModel ProcessTestPayment(
            int bookingID,
            int customerID,
            bool successful)
        {
            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        decimal amount;
                        string reference;
                        string status;

                        string bookingSql = @"
                            SELECT BookingReference, FinalAmount, BookingStatus,
                                   DiscountID
                            FROM bookings
                            WHERE BookingID = @BookingID
                              AND CustomerID = @CustomerID
                            FOR UPDATE";

                        int? discountID;

                        using (var cmd = new MySqlCommand(bookingSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@BookingID", bookingID);
                            cmd.Parameters.AddWithValue("@CustomerID", customerID);

                            using (var reader = cmd.ExecuteReader())
                            {
                                if (!reader.Read())
                                    throw new Exception("Booking not found.");

                                reference = reader["BookingReference"].ToString();
                                amount = Convert.ToDecimal(reader["FinalAmount"]);
                                status = reader["BookingStatus"].ToString();
                                discountID = reader["DiscountID"] == DBNull.Value
                                    ? (int?)null
                                    : Convert.ToInt32(reader["DiscountID"]);
                            }
                        }

                        if (status == "CONFIRMED")
                            throw new Exception("This booking has already been paid.");

                        if (status != "PENDING")
                            throw new Exception("This booking cannot be paid.");

                        if (successful)
                        {
                            string stockSql = @"
                                SELECT bd.TicketID, bd.Quantity,
                                       t.TotalQuantity, t.SoldQuantity
                                FROM bookingdetails bd
                                INNER JOIN tickets t ON bd.TicketID = t.TicketID
                                WHERE bd.BookingID = @BookingID
                                FOR UPDATE";

                            var stockItems = new List<Tuple<int, int, int, int>>();

                            using (var cmd = new MySqlCommand(stockSql, con, transaction))
                            {
                                cmd.Parameters.AddWithValue("@BookingID", bookingID);

                                using (var reader = cmd.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        stockItems.Add(Tuple.Create(
                                            Convert.ToInt32(reader["TicketID"]),
                                            Convert.ToInt32(reader["Quantity"]),
                                            Convert.ToInt32(reader["TotalQuantity"]),
                                            Convert.ToInt32(reader["SoldQuantity"])));
                                    }
                                }
                            }

                            if (stockItems.Count == 0)
                                throw new Exception("No booking details were found.");

                            foreach (var item in stockItems)
                            {
                                if (item.Item2 > item.Item3 - item.Item4)
                                    throw new Exception("Not enough ticket stock remains. Payment cannot be confirmed.");
                            }

                            if (discountID.HasValue)
                            {
                                string discountCheck = @"
                                    SELECT MaxUses, UsedCount, IsActive,
                                           StartDate, EndDate
                                    FROM discounts
                                    WHERE DiscountID = @DiscountID
                                    FOR UPDATE";

                                using (var cmd = new MySqlCommand(discountCheck, con, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@DiscountID", discountID.Value);

                                    using (var reader = cmd.ExecuteReader())
                                    {
                                        if (!reader.Read())
                                            throw new Exception("The applied discount is no longer available.");

                                        bool active = Convert.ToInt32(reader["IsActive"]) == 1;
                                        int used = Convert.ToInt32(reader["UsedCount"]);
                                        int? max = reader["MaxUses"] == DBNull.Value
                                            ? (int?)null
                                            : Convert.ToInt32(reader["MaxUses"]);

                                        DateTime start = Convert.ToDateTime(reader["StartDate"]);
                                        DateTime end = Convert.ToDateTime(reader["EndDate"]);

                                        if (!active || DateTime.Now < start || DateTime.Now > end)
                                            throw new Exception("The applied discount is no longer valid.");

                                        if (max.HasValue && used >= max.Value)
                                            throw new Exception("The discount usage limit has been reached.");
                                    }
                                }

                                string useDiscount = @"
                                    UPDATE discounts
                                    SET UsedCount = UsedCount + 1
                                    WHERE DiscountID = @DiscountID";

                                using (var cmd = new MySqlCommand(useDiscount, con, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@DiscountID", discountID.Value);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            foreach (var item in stockItems)
                            {
                                string updateStock = @"
                                    UPDATE tickets
                                    SET SoldQuantity = SoldQuantity + @Quantity
                                    WHERE TicketID = @TicketID
                                      AND SoldQuantity + @Quantity <= TotalQuantity";

                                using (var cmd = new MySqlCommand(updateStock, con, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@Quantity", item.Item2);
                                    cmd.Parameters.AddWithValue("@TicketID", item.Item1);

                                    if (cmd.ExecuteNonQuery() != 1)
                                        throw new Exception("Ticket stock could not be updated.");
                                }
                            }

                            string confirmSql = @"
                                UPDATE bookings
                                SET BookingStatus = 'CONFIRMED'
                                WHERE BookingID = @BookingID
                                  AND CustomerID = @CustomerID
                                  AND BookingStatus = 'PENDING'";

                            using (var cmd = new MySqlCommand(confirmSql, con, transaction))
                            {
                                cmd.Parameters.AddWithValue("@BookingID", bookingID);
                                cmd.Parameters.AddWithValue("@CustomerID", customerID);

                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new Exception("Booking confirmation failed.");
                            }
                        }

                        string transactionReference = "TEST-" +
                            Guid.NewGuid().ToString("N").ToUpper();

                        string paymentSql = @"
                            INSERT INTO payments
                            (BookingID, TransactionReference, PaymentMethod,
                             PaymentAmount, PaymentStatus, GatewayName, PaidAt)
                            VALUES
                            (@BookingID, @TransactionReference, 'TEST',
                             @Amount, @PaymentStatus, 'StarEvents Test Gateway', @PaidAt)";

                        using (var cmd = new MySqlCommand(paymentSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@BookingID", bookingID);
                            cmd.Parameters.AddWithValue("@TransactionReference", transactionReference);
                            cmd.Parameters.AddWithValue("@Amount", amount);
                            cmd.Parameters.AddWithValue("@PaymentStatus",
                                successful ? "SUCCESS" : "FAILED");
                            cmd.Parameters.AddWithValue("@PaidAt",
                                successful ? (object)DateTime.Now : DBNull.Value);

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        return new CustomerPaymentResultViewModel
                        {
                            BookingID = bookingID,
                            BookingReference = reference,
                            PaymentStatus = successful ? "SUCCESS" : "FAILED",
                            Amount = amount,
                            Message = successful
                                ? "Your test payment was successful. Your booking is confirmed."
                                : "Your test payment failed. Your booking remains pending."
                        };
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
