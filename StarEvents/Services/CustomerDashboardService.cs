
using System;
using StarEvents.Database;
using StarEvents.Models;
using MySql.Data.MySqlClient;

namespace StarEvents.Services
{
    public class CustomerDashboardService
    {
        private readonly CustomerEventService eventService =
            new CustomerEventService();

        public int GetCustomerID(int userID)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT CustomerID
                    FROM Customers
                    WHERE UserID = @UserID
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userID);

                    object result = cmd.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                        return 0;

                    return Convert.ToInt32(result);
                }
            }
        }

        public CustomerDashboardViewModel GetDashboard(int customerID)
        {
            CustomerDashboardViewModel model =
                new CustomerDashboardViewModel();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        u.FullName,
                        c.LoyaltyBalance,
                        COUNT(DISTINCT b.BookingID) AS TotalBookings,
                        COUNT(DISTINCT CASE
                            WHEN b.BookingStatus = 'CONFIRMED'
                            THEN b.BookingID
                        END) AS ConfirmedBookings,
                        COALESCE(SUM(
                            CASE
                                WHEN b.BookingStatus = 'CONFIRMED'
                                THEN bd.Quantity
                                ELSE 0
                            END
                        ), 0) AS TotalTickets
                    FROM Customers c
                    INNER JOIN Users u ON c.UserID = u.UserID
                    LEFT JOIN Bookings b ON c.CustomerID = b.CustomerID
                    LEFT JOIN BookingDetails bd ON b.BookingID = bd.BookingID
                    WHERE c.CustomerID = @CustomerID
                    GROUP BY
                        u.FullName,
                        c.LoyaltyBalance";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.CustomerName = reader["FullName"].ToString();
                            model.LoyaltyBalance =
                                Convert.ToInt32(reader["LoyaltyBalance"]);
                            model.TotalBookings =
                                Convert.ToInt32(reader["TotalBookings"]);
                            model.ConfirmedBookings =
                                Convert.ToInt32(reader["ConfirmedBookings"]);
                            model.TotalTickets =
                                Convert.ToInt32(reader["TotalTickets"]);
                        }
                    }
                }
            }

            model.UpcomingEvents =
                eventService.GetPublishedEvents(null, null, 4);

            return model;
        }
    }
}
