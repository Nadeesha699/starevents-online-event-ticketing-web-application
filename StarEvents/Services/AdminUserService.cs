
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminUserService
    {
        // GET CUSTOMERS AND ORGANIZERS
        public List<ManageUserViewModel> GetUsers(
            string search = null,
            string role = null)
        {
            List<ManageUserViewModel> users =
                new List<ManageUserViewModel>();

            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT
                        u.UserID,
                        u.FullName,
                        u.Email,
                        u.Role,
                        u.IsActive,

                        COALESCE(c.Phone, '') AS Phone,
                        COALESCE(c.Address, '') AS CustomerAddress,

                        COALESCE(o.BusinessName, '') AS BusinessName,
                        COALESCE(o.ContactNumber, '') AS ContactNumber,
                        COALESCE(o.BusinessAddress, '') AS BusinessAddress

                    FROM Users u

                    LEFT JOIN Customers c
                        ON u.UserID = c.UserID

                    LEFT JOIN Organizers o
                        ON u.UserID = o.UserID

                    WHERE u.Role IN ('CUSTOMER', 'ORGANIZER')
                ";

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query += @"
                        AND (
                            u.FullName LIKE @Search
                            OR u.Email LIKE @Search
                            OR c.Phone LIKE @Search
                            OR o.BusinessName LIKE @Search
                        )";
                }

                if (!string.IsNullOrWhiteSpace(role) &&
                    (role == "CUSTOMER" || role == "ORGANIZER"))
                {
                    query += " AND u.Role = @Role";
                }

                query += " ORDER BY u.CreatedAt DESC";

                using (var cmd = new MySqlCommand(query, con))
                {
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        cmd.Parameters.AddWithValue(
                            "@Search", "%" + search.Trim() + "%");
                    }

                    if (!string.IsNullOrWhiteSpace(role) &&
                        (role == "CUSTOMER" || role == "ORGANIZER"))
                    {
                        cmd.Parameters.AddWithValue("@Role", role);
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ManageUserViewModel user =
                                new ManageUserViewModel();

                            user.UserID = Convert.ToInt32(
                                reader["UserID"]);

                            user.FullName =
                                reader["FullName"].ToString();

                            user.Email =
                                reader["Email"].ToString();

                            user.Role =
                                reader["Role"].ToString();

                            user.IsActive =
                                Convert.ToBoolean(reader["IsActive"]);

                            user.Phone =
                                reader["Phone"].ToString();

                            user.Address =
                                reader["CustomerAddress"].ToString();

                            user.BusinessName =
                                reader["BusinessName"].ToString();

                            user.ContactNumber =
                                reader["ContactNumber"].ToString();

                            user.BusinessAddress =
                                reader["BusinessAddress"].ToString();

                            users.Add(user);
                        }
                    }
                }
            }

            return users;
        }

        // ACTIVATE / DEACTIVATE USER
        public bool UpdateUserStatus(int userId, bool isActive)
        {
            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    UPDATE Users
                    SET IsActive = @IsActive
                    WHERE UserID = @UserID
                    AND Role IN ('CUSTOMER', 'ORGANIZER')";

                using (var cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@IsActive", isActive);

                    cmd.Parameters.AddWithValue(
                        "@UserID", userId);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // EDIT USER DETAILS
        public string UpdateUser(ManageUserViewModel user)
        {
            using (var con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        string actualRole = "";

                        // Get the actual role from the database
                        using (var cmd = new MySqlCommand(
                            @"SELECT Role FROM Users
                              WHERE UserID = @UserID",
                            con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@UserID", user.UserID);

                            object result = cmd.ExecuteScalar();

                            if (result == null)
                            {
                                transaction.Rollback();
                                return "User account was not found.";
                            }

                            actualRole = result.ToString();
                        }

                        if (actualRole != "CUSTOMER" &&
                            actualRole != "ORGANIZER")
                        {
                            transaction.Rollback();
                            return "This account cannot be edited.";
                        }

                        // Check duplicate email
                        using (var cmd = new MySqlCommand(
                            @"SELECT COUNT(*)
                              FROM Users
                              WHERE Email = @Email
                              AND UserID <> @UserID",
                            con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@Email", user.Email.Trim());

                            cmd.Parameters.AddWithValue(
                                "@UserID", user.UserID);

                            int duplicateCount =
                                Convert.ToInt32(cmd.ExecuteScalar());

                            if (duplicateCount > 0)
                            {
                                transaction.Rollback();
                                return "This email address is already registered.";
                            }
                        }

                        // Update main user account
                        using (var cmd = new MySqlCommand(
                            @"UPDATE Users
                              SET FullName = @FullName,
                                  Email = @Email
                              WHERE UserID = @UserID",
                            con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@FullName", user.FullName.Trim());

                            cmd.Parameters.AddWithValue(
                                "@Email", user.Email.Trim());

                            cmd.Parameters.AddWithValue(
                                "@UserID", user.UserID);

                            cmd.ExecuteNonQuery();
                        }

                        // Update customer profile
                        if (actualRole == "CUSTOMER")
                        {
                            using (var cmd = new MySqlCommand(
                                @"UPDATE Customers
                                  SET Phone = @Phone,
                                      Address = @Address
                                  WHERE UserID = @UserID",
                                con, transaction))
                            {
                                cmd.Parameters.AddWithValue(
                                    "@Phone",
                                    (user.Phone ?? "").Trim());

                                cmd.Parameters.AddWithValue(
                                    "@Address",
                                    user.Address ?? "");

                                cmd.Parameters.AddWithValue(
                                    "@UserID", user.UserID);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Update organizer profile
                        if (actualRole == "ORGANIZER")
                        {
                            using (var cmd = new MySqlCommand(
                                @"UPDATE Organizers
                                  SET BusinessName = @BusinessName,
                                      ContactNumber = @ContactNumber,
                                      BusinessAddress = @BusinessAddress
                                  WHERE UserID = @UserID",
                                con, transaction))
                            {
                                cmd.Parameters.AddWithValue(
                                    "@BusinessName",
                                    (user.BusinessName ?? "").Trim());

                                cmd.Parameters.AddWithValue(
                                    "@ContactNumber",
                                    (user.ContactNumber ?? "").Trim());

                                cmd.Parameters.AddWithValue(
                                    "@BusinessAddress",
                                    user.BusinessAddress ?? "");

                                cmd.Parameters.AddWithValue(
                                    "@UserID", user.UserID);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();

                        return null;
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
