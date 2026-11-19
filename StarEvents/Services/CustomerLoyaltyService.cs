
using System;
using MySql.Data.MySqlClient;
using StarEvents.Models;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class CustomerLoyaltyService
    {
        public CustomerLoyaltyViewModel GetLoyaltyDetails(int customerID)
        {
            CustomerLoyaltyViewModel model = new CustomerLoyaltyViewModel();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                // Get current loyalty balance.
                string balanceQuery = @"
                    SELECT LoyaltyBalance
                    FROM customers
                    WHERE CustomerID = @CustomerID
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(balanceQuery, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        model.LoyaltyBalance = Convert.ToInt32(result);
                    }
                }

                // Get totals from the loyalty transaction ledger.
                string totalsQuery = @"
                    SELECT
                        COALESCE(SUM(
                            CASE WHEN TransactionType = 'EARN'
                            THEN Points ELSE 0 END
                        ), 0) AS TotalEarned,

                        COALESCE(SUM(
                            CASE WHEN TransactionType = 'REDEEM'
                            THEN Points ELSE 0 END
                        ), 0) AS TotalRedeemed,

                        COALESCE(SUM(
                            CASE WHEN TransactionType = 'ADJUST'
                            THEN Points ELSE 0 END
                        ), 0) AS TotalAdjusted

                    FROM loyaltypoints
                    WHERE CustomerID = @CustomerID";

                using (MySqlCommand cmd = new MySqlCommand(totalsQuery, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.TotalEarned =
                                Convert.ToInt32(reader["TotalEarned"]);

                            model.TotalRedeemed =
                                Convert.ToInt32(reader["TotalRedeemed"]);

                            model.TotalAdjusted =
                                Convert.ToInt32(reader["TotalAdjusted"]);
                        }
                    }
                }

                // Get transaction history.
                string historyQuery = @"
                    SELECT
                        lp.LoyaltyID,
                        lp.BookingID,
                        lp.Points,
                        lp.TransactionType,
                        lp.Description,
                        lp.CreatedAt,

                        b.BookingReference,

                        (
                            SELECT e.EventName
                            FROM bookingdetails bd
                            INNER JOIN tickets t
                                ON bd.TicketID = t.TicketID
                            INNER JOIN events e
                                ON t.EventID = e.EventID
                            WHERE bd.BookingID = lp.BookingID
                            LIMIT 1
                        ) AS EventName

                    FROM loyaltypoints lp

                    LEFT JOIN bookings b
                        ON lp.BookingID = b.BookingID
                        AND b.CustomerID = lp.CustomerID

                    WHERE lp.CustomerID = @CustomerID

                    ORDER BY lp.CreatedAt DESC, lp.LoyaltyID DESC";

                using (MySqlCommand cmd = new MySqlCommand(historyQuery, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerLoyaltyTransactionViewModel transaction =
                                new CustomerLoyaltyTransactionViewModel();

                            transaction.LoyaltyID =
                                Convert.ToInt32(reader["LoyaltyID"]);

                            transaction.BookingID =
                                reader["BookingID"] == DBNull.Value
                                ? (int?)null
                                : Convert.ToInt32(reader["BookingID"]);

                            transaction.BookingReference =
                                reader["BookingReference"] == DBNull.Value
                                ? "-"
                                : reader["BookingReference"].ToString();

                            transaction.EventName =
                                reader["EventName"] == DBNull.Value
                                ? "-"
                                : reader["EventName"].ToString();

                            transaction.Points =
                                Convert.ToInt32(reader["Points"]);

                            transaction.TransactionType =
                                reader["TransactionType"].ToString();

                            transaction.Description =
                                reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString();

                            transaction.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            model.Transactions.Add(transaction);
                        }
                    }
                }
            }

            return model;
        }
    }
}
