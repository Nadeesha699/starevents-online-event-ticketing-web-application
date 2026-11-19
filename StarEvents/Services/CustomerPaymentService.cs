using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class CustomerPaymentService
    {
        public CustomerPaymentHistoryListViewModel GetPaymentHistory(
            int customerID,
            string searchTerm,
            string statusFilter)
        {
            CustomerPaymentHistoryListViewModel model =
                new CustomerPaymentHistoryListViewModel();

            model.SearchTerm = searchTerm;
            model.StatusFilter = statusFilter;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        p.PaymentID,
                        p.BookingID,
                        p.TransactionReference,
                        p.PaymentMethod,
                        p.PaymentAmount,
                        p.PaymentStatus,
                        p.GatewayName,
                        p.CreatedAt,
                        p.PaidAt,

                        b.BookingReference,

                        (
                            SELECT e.EventName
                            FROM bookingdetails bd
                            INNER JOIN tickets t
                                ON bd.TicketID = t.TicketID
                            INNER JOIN events e
                                ON t.EventID = e.EventID
                            WHERE bd.BookingID = b.BookingID
                            LIMIT 1
                        ) AS EventName,

                        (
                            SELECT COALESCE(SUM(bd.Quantity), 0)
                            FROM bookingdetails bd
                            WHERE bd.BookingID = b.BookingID
                        ) AS TicketQuantity

                    FROM payments p

                    INNER JOIN bookings b
                        ON p.BookingID = b.BookingID

                    WHERE b.CustomerID = @CustomerID";

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    sql += @"
                        AND (
                            b.BookingReference LIKE @SearchTerm
                            OR p.TransactionReference LIKE @SearchTerm
                        )";
                }

                if (!string.IsNullOrWhiteSpace(statusFilter) &&
                    (statusFilter == "PENDING" ||
                     statusFilter == "SUCCESS" ||
                     statusFilter == "FAILED" ||
                     statusFilter == "REFUNDED"))
                {
                    sql += " AND p.PaymentStatus = @StatusFilter";
                }

                sql += " ORDER BY p.CreatedAt DESC, p.PaymentID DESC";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    if (!string.IsNullOrWhiteSpace(searchTerm))
                    {
                        cmd.Parameters.AddWithValue(
                            "@SearchTerm",
                            "%" + searchTerm.Trim() + "%");
                    }

                    if (!string.IsNullOrWhiteSpace(statusFilter) &&
                        (statusFilter == "PENDING" ||
                         statusFilter == "SUCCESS" ||
                         statusFilter == "FAILED" ||
                         statusFilter == "REFUNDED"))
                    {
                        cmd.Parameters.AddWithValue(
                            "@StatusFilter", statusFilter);
                    }

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerPaymentHistoryViewModel payment =
                                new CustomerPaymentHistoryViewModel();

                            payment.PaymentID =
                                Convert.ToInt32(reader["PaymentID"]);

                            payment.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            payment.BookingReference =
                                reader["BookingReference"].ToString();

                            payment.TransactionReference =
                                reader["TransactionReference"] == DBNull.Value
                                ? "-"
                                : reader["TransactionReference"].ToString();

                            payment.PaymentMethod =
                                reader["PaymentMethod"].ToString();

                            payment.PaymentStatus =
                                reader["PaymentStatus"].ToString();

                            payment.GatewayName =
                                reader["GatewayName"] == DBNull.Value
                                ? "-"
                                : reader["GatewayName"].ToString();

                            payment.PaymentAmount =
                                Convert.ToDecimal(reader["PaymentAmount"]);

                            payment.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            payment.PaidAt =
                                reader["PaidAt"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["PaidAt"]);

                            payment.EventName =
                                reader["EventName"] == DBNull.Value
                                ? "Event information unavailable"
                                : reader["EventName"].ToString();

                            payment.TicketQuantity =
                                Convert.ToInt32(reader["TicketQuantity"]);

                            model.Payments.Add(payment);
                        }
                    }
                }
            }

            return model;
        }

        public CustomerPaymentDetailsViewModel GetPaymentDetails(
            int customerID,
            int paymentID)
        {
            CustomerPaymentDetailsViewModel model = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string paymentSql = @"
                    SELECT
                        p.PaymentID,
                        p.BookingID,
                        p.TransactionReference,
                        p.PaymentMethod,
                        p.PaymentAmount,
                        p.PaymentStatus,
                        p.GatewayName,
                        p.CreatedAt,
                        p.PaidAt,

                        b.BookingReference,
                        b.TotalAmount,
                        b.DiscountAmount,
                        b.FinalAmount

                    FROM payments p

                    INNER JOIN bookings b
                        ON p.BookingID = b.BookingID

                    WHERE p.PaymentID = @PaymentID
                      AND b.CustomerID = @CustomerID

                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(paymentSql, con))
                {
                    cmd.Parameters.AddWithValue("@PaymentID", paymentID);
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new CustomerPaymentDetailsViewModel();

                            model.Payment.PaymentID =
                                Convert.ToInt32(reader["PaymentID"]);

                            model.Payment.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            model.Payment.BookingReference =
                                reader["BookingReference"].ToString();

                            model.Payment.TransactionReference =
                                reader["TransactionReference"] == DBNull.Value
                                ? "-"
                                : reader["TransactionReference"].ToString();

                            model.Payment.PaymentMethod =
                                reader["PaymentMethod"].ToString();

                            model.Payment.PaymentStatus =
                                reader["PaymentStatus"].ToString();

                            model.Payment.GatewayName =
                                reader["GatewayName"] == DBNull.Value
                                ? "-"
                                : reader["GatewayName"].ToString();

                            model.Payment.PaymentAmount =
                                Convert.ToDecimal(reader["PaymentAmount"]);

                            model.Payment.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            model.Payment.PaidAt =
                                reader["PaidAt"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["PaidAt"]);

                            model.BookingTotal =
                                Convert.ToDecimal(reader["TotalAmount"]);

                            model.DiscountAmount =
                                Convert.ToDecimal(reader["DiscountAmount"]);

                            model.FinalAmount =
                                Convert.ToDecimal(reader["FinalAmount"]);
                        }
                    }
                }

                if (model == null)
                    return null;

                string itemsSql = @"
                    SELECT
                        e.EventName,
                        t.TicketType,
                        bd.Quantity,
                        bd.UnitPrice,
                        bd.SubTotal

                    FROM bookingdetails bd

                    INNER JOIN tickets t
                        ON bd.TicketID = t.TicketID

                    INNER JOIN events e
                        ON t.EventID = e.EventID

                    WHERE bd.BookingID = @BookingID

                    ORDER BY bd.BookingDetailID";

                using (MySqlCommand cmd = new MySqlCommand(itemsSql, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@BookingID", model.Payment.BookingID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerPaymentItemViewModel item =
                                new CustomerPaymentItemViewModel();

                            item.EventName =
                                reader["EventName"].ToString();

                            item.TicketType =
                                reader["TicketType"].ToString();

                            item.Quantity =
                                Convert.ToInt32(reader["Quantity"]);

                            item.UnitPrice =
                                Convert.ToDecimal(reader["UnitPrice"]);

                            item.SubTotal =
                                Convert.ToDecimal(reader["SubTotal"]);

                            model.Items.Add(item);
                        }
                    }
                }
            }

            return model;
        }
    }
}