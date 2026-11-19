
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminPaymentService
    {
        public List<ManagePaymentViewModel> GetPayments(
            string searchTerm = "",
            string status = "")
        {
            List<ManagePaymentViewModel> payments =
                new List<ManagePaymentViewModel>();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                string query = @"
                    SELECT
                        p.PaymentID,
                        p.BookingID,
                        b.BookingReference,
                        u.FullName AS CustomerName,
                        u.Email AS CustomerEmail,
                        p.TransactionReference,
                        p.PaymentMethod,
                        p.PaymentAmount,
                        p.PaymentStatus,
                        p.GatewayName,
                        p.PaidAt,
                        p.CreatedAt
                    FROM Payments p
                    INNER JOIN Bookings b
                        ON p.BookingID = b.BookingID
                    INNER JOIN Customers c
                        ON b.CustomerID = c.CustomerID
                    INNER JOIN Users u
                        ON c.UserID = u.UserID
                    WHERE
                        (@Search = ''
                         OR b.BookingReference LIKE @SearchLike
                         OR u.FullName LIKE @SearchLike
                         OR u.Email LIKE @SearchLike
                         OR p.TransactionReference LIKE @SearchLike)
                    AND
                        (@Status = '' OR p.PaymentStatus = @Status)
                    ORDER BY p.CreatedAt DESC";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@Search", searchTerm ?? "");

                    command.Parameters.AddWithValue(
                        "@SearchLike", "%" + (searchTerm ?? "") + "%");

                    command.Parameters.AddWithValue(
                        "@Status", status ?? "");

                    connection.Open();

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ManagePaymentViewModel payment =
                                new ManagePaymentViewModel();

                            payment.PaymentID =
                                Convert.ToInt32(reader["PaymentID"]);

                            payment.BookingID =
                                Convert.ToInt32(reader["BookingID"]);

                            payment.BookingReference =
                                reader["BookingReference"].ToString();

                            payment.CustomerName =
                                reader["CustomerName"].ToString();

                            payment.CustomerEmail =
                                reader["CustomerEmail"].ToString();

                            payment.TransactionReference =
                                reader["TransactionReference"] == DBNull.Value
                                ? ""
                                : reader["TransactionReference"].ToString();

                            payment.PaymentMethod =
                                reader["PaymentMethod"].ToString();

                            payment.PaymentAmount =
                                Convert.ToDecimal(reader["PaymentAmount"]);

                            payment.PaymentStatus =
                                reader["PaymentStatus"].ToString();

                            payment.GatewayName =
                                reader["GatewayName"] == DBNull.Value
                                ? ""
                                : reader["GatewayName"].ToString();

                            payment.PaidAt =
                                reader["PaidAt"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["PaidAt"]);

                            payment.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            payments.Add(payment);
                        }
                    }
                }
            }

            return payments;
        }

        public PaymentStatisticsViewModel GetStatistics()
        {
            PaymentStatisticsViewModel statistics =
                new PaymentStatisticsViewModel();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                string query = @"
                    SELECT
                        COUNT(*) AS TotalPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'PENDING'
                            THEN 1 ELSE 0 END), 0) AS PendingPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'SUCCESS'
                            THEN 1 ELSE 0 END), 0) AS SuccessfulPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'FAILED'
                            THEN 1 ELSE 0 END), 0) AS FailedPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'REFUNDED'
                            THEN 1 ELSE 0 END), 0) AS RefundedPayments,

                        COALESCE(SUM(
                            CASE WHEN PaymentStatus = 'SUCCESS'
                            THEN PaymentAmount ELSE 0 END), 0) AS TotalRevenue

                    FROM Payments";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    connection.Open();

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            statistics.TotalPayments =
                                Convert.ToInt32(reader["TotalPayments"]);

                            statistics.PendingPayments =
                                Convert.ToInt32(reader["PendingPayments"]);

                            statistics.SuccessfulPayments =
                                Convert.ToInt32(reader["SuccessfulPayments"]);

                            statistics.FailedPayments =
                                Convert.ToInt32(reader["FailedPayments"]);

                            statistics.RefundedPayments =
                                Convert.ToInt32(reader["RefundedPayments"]);

                            statistics.TotalRevenue =
                                Convert.ToDecimal(reader["TotalRevenue"]);
                        }
                    }
                }
            }

            return statistics;
        }
    }
}
