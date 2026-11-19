
using System;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AccountService
    {
        // Register Customer
        public bool RegisterCustomer(
            User user, Customer customer)
        {
            using (MySqlConnection con =
                   DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Insert user account
                        string userQuery = @"
                            INSERT INTO Users
                            (
                                FullName,
                                Email,
                                PasswordHash,
                                Role,
                                IsActive,
                                CreatedAt
                            )
                            VALUES
                            (
                                @FullName,
                                @Email,
                                @PasswordHash,
                                'CUSTOMER',
                                1,
                                NOW()
                            );

                            SELECT LAST_INSERT_ID();";

                        int userId;

                        using (MySqlCommand cmd =
                               new MySqlCommand(
                                   userQuery, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@FullName", user.FullName);

                            cmd.Parameters.AddWithValue(
                                "@Email", user.Email);

                            cmd.Parameters.AddWithValue(
                                "@PasswordHash",
                                PasswordHelper.HashPassword(
                                    user.PasswordHash));

                            userId = Convert.ToInt32(
                                cmd.ExecuteScalar());
                        }

                        // Insert customer details
                        string customerQuery = @"
                            INSERT INTO Customers
                            (
                                UserID,
                                Phone,
                                Address,
                                LoyaltyBalance
                            )
                            VALUES
                            (
                                @UserID,
                                @Phone,
                                @Address,
                                0
                            )";

                        using (MySqlCommand cmd =
                               new MySqlCommand(
                                   customerQuery, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@UserID", userId);

                            cmd.Parameters.AddWithValue(
                                "@Phone", customer.Phone);

                            cmd.Parameters.AddWithValue(
                                "@Address",
                                customer.Address ?? "");

                            cmd.ExecuteNonQuery();
                        }

                        // Save both records
                        transaction.Commit();

                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // Register Organizer
        public bool RegisterOrganizer(
            User user, Organizer organizer)
        {
            using (MySqlConnection con =
                   DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Insert user account
                        string userQuery = @"
                            INSERT INTO Users
                            (
                                FullName,
                                Email,
                                PasswordHash,
                                Role,
                                IsActive,
                                CreatedAt
                            )
                            VALUES
                            (
                                @FullName,
                                @Email,
                                @PasswordHash,
                                'ORGANIZER',
                                1,
                                NOW()
                            );

                            SELECT LAST_INSERT_ID();";

                        int userId;

                        using (MySqlCommand cmd =
                               new MySqlCommand(
                                   userQuery, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@FullName", user.FullName);

                            cmd.Parameters.AddWithValue(
                                "@Email", user.Email);

                            cmd.Parameters.AddWithValue(
                                "@PasswordHash",
                                PasswordHelper.HashPassword(
                                    user.PasswordHash));

                            userId = Convert.ToInt32(
                                cmd.ExecuteScalar());
                        }

                        // Insert organizer details
                        string organizerQuery = @"
                            INSERT INTO Organizers
                            (
                                UserID,
                                BusinessName,
                                ContactNumber,
                                BusinessAddress
                            )
                            VALUES
                            (
                                @UserID,
                                @BusinessName,
                                @ContactNumber,
                                @BusinessAddress
                            )";

                        using (MySqlCommand cmd =
                               new MySqlCommand(
                                   organizerQuery, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@UserID", userId);

                            cmd.Parameters.AddWithValue(
                                "@BusinessName",
                                organizer.BusinessName);

                            cmd.Parameters.AddWithValue(
                                "@ContactNumber",
                                organizer.ContactNumber);

                            cmd.Parameters.AddWithValue(
                                "@BusinessAddress",
                                organizer.BusinessAddress ?? "");

                            cmd.ExecuteNonQuery();
                        }

                        // Save both records
                        transaction.Commit();

                        return true;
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
