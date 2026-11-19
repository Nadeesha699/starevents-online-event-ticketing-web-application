
using System;
using MySql.Data.MySqlClient;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class DashboardService
    {
        private int GetCount(string query, params MySqlParameter[] parameters)
        {
            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private decimal GetAmount(string query, params MySqlParameter[] parameters)
        {
            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    object result = cmd.ExecuteScalar();

                    return result == null || result == DBNull.Value
                        ? 0
                        : Convert.ToDecimal(result);
                }
            }
        }

        // ADMIN DASHBOARD

        public int GetTotalUsers()
        {
            return GetCount("SELECT COUNT(*) FROM Users");
        }

        public int GetTotalCustomers()
        {
            return GetCount("SELECT COUNT(*) FROM Customers");
        }

        public int GetTotalOrganizers()
        {
            return GetCount("SELECT COUNT(*) FROM Organizers");
        }

        public int GetTotalEvents()
        {
            return GetCount("SELECT COUNT(*) FROM Events");
        }

        public int GetTotalVenues()
        {
            return GetCount("SELECT COUNT(*) FROM Venues");
        }

        public int GetTotalBookings()
        {
            return GetCount("SELECT COUNT(*) FROM Bookings");
        }

        public int GetTotalPayments()
        {
            return GetCount(
                "SELECT COUNT(*) FROM Payments WHERE PaymentStatus = 'SUCCESS'");
        }

        public decimal GetTotalRevenue()
        {
            return GetAmount(
                "SELECT COALESCE(SUM(PaymentAmount), 0) FROM Payments WHERE PaymentStatus = 'SUCCESS'");
        }

        // CUSTOMER DASHBOARD

        public int GetCustomerBookings(int userId)
        {
            return GetCount(@"
                SELECT COUNT(*)
                FROM Bookings b
                INNER JOIN Customers c ON b.CustomerID = c.CustomerID
                WHERE c.UserID = @UserID",
                new MySqlParameter("@UserID", userId));
        }

        public int GetCustomerValidTickets(int userId)
        {
            return GetCount(@"
                SELECT COUNT(*)
                FROM ETickets et
                INNER JOIN BookingDetails bd
                    ON et.BookingDetailID = bd.BookingDetailID
                INNER JOIN Bookings b
                    ON bd.BookingID = b.BookingID
                INNER JOIN Customers c
                    ON b.CustomerID = c.CustomerID
                WHERE c.UserID = @UserID
                AND et.TicketStatus = 'VALID'",
                new MySqlParameter("@UserID", userId));
        }

        public int GetCustomerLoyaltyPoints(int userId)
        {
            return GetCount(@"
                SELECT COALESCE(SUM(lp.Points), 0)
                FROM LoyaltyPoints lp
                INNER JOIN Customers c ON lp.CustomerID = c.CustomerID
                WHERE c.UserID = @UserID",
                new MySqlParameter("@UserID", userId));
        }

        public int GetAvailableEvents()
        {
            return GetCount(@"
                SELECT COUNT(*)
                FROM Events
                WHERE EventStatus = 'PUBLISHED'
                AND EventDate >= CURDATE()");
        }

        // ORGANIZER DASHBOARD

        public int GetOrganizerEvents(int userId)
        {
            return GetCount(@"
                SELECT COUNT(*)
                FROM Events e
                INNER JOIN Organizers o ON e.OrganizerID = o.OrganizerID
                WHERE o.UserID = @UserID",
                new MySqlParameter("@UserID", userId));
        }

        public int GetOrganizerPublishedEvents(int userId)
        {
            return GetCount(@"
                SELECT COUNT(*)
                FROM Events e
                INNER JOIN Organizers o ON e.OrganizerID = o.OrganizerID
                WHERE o.UserID = @UserID
                AND e.EventStatus = 'PUBLISHED'",
                new MySqlParameter("@UserID", userId));
        }

        public int GetOrganizerTicketsSold(int userId)
        {
            return GetCount(@"
                SELECT COALESCE(SUM(bd.Quantity), 0)
                FROM BookingDetails bd
                INNER JOIN Tickets t ON bd.TicketID = t.TicketID
                INNER JOIN Events e ON t.EventID = e.EventID
                INNER JOIN Organizers o ON e.OrganizerID = o.OrganizerID
                INNER JOIN Bookings b ON bd.BookingID = b.BookingID
                INNER JOIN Payments p ON p.BookingID = b.BookingID
                WHERE o.UserID = @UserID
                AND p.PaymentStatus = 'SUCCESS'",
                new MySqlParameter("@UserID", userId));
        }

        public int GetOrganizerBookings(int userId)
        {
            return GetCount(@"
                SELECT COUNT(DISTINCT b.BookingID)
                FROM Bookings b
                INNER JOIN BookingDetails bd ON b.BookingID = bd.BookingID
                INNER JOIN Tickets t ON bd.TicketID = t.TicketID
                INNER JOIN Events e ON t.EventID = e.EventID
                INNER JOIN Organizers o ON e.OrganizerID = o.OrganizerID
                WHERE o.UserID = @UserID",
                new MySqlParameter("@UserID", userId));
        }

        public decimal GetOrganizerRevenue(int userId)
        {
            return GetAmount(@"
                SELECT COALESCE(SUM(p.PaymentAmount), 0)
                FROM Payments p
                WHERE p.PaymentStatus = 'SUCCESS'
                AND EXISTS (
                    SELECT 1
                    FROM Bookings b
                    INNER JOIN BookingDetails bd ON b.BookingID = bd.BookingID
                    INNER JOIN Tickets t ON bd.TicketID = t.TicketID
                    INNER JOIN Events e ON t.EventID = e.EventID
                    INNER JOIN Organizers o ON e.OrganizerID = o.OrganizerID
                    WHERE b.BookingID = p.BookingID
                    AND o.UserID = @UserID
                )",
                new MySqlParameter("@UserID", userId));
        }
    }
}
