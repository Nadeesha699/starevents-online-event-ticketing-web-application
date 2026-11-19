using System;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminProfileService
    {
        // ==========================================
        // GET ADMIN PROFILE
        // ==========================================

        public AdminProfileViewModel GetProfile(int userID)
        {
            AdminProfileViewModel profile = null;

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                string query = @"
                    SELECT UserID, FullName, Email, Role
                    FROM Users
                    WHERE UserID = @UserID
                    AND Role = 'ADMIN'
                    LIMIT 1;";

                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@UserID", userID);

                    connection.Open();

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            profile = new AdminProfileViewModel
                            {
                                UserID = Convert.ToInt32(
                                    reader["UserID"]),

                                FullName = reader["FullName"] == DBNull.Value
                                    ? ""
                                    : reader["FullName"].ToString(),

                                Email = reader["Email"] == DBNull.Value
                                    ? ""
                                    : reader["Email"].ToString(),

                                Role = reader["Role"] == DBNull.Value
                                    ? "ADMIN"
                                    : reader["Role"].ToString()
                            };
                        }
                    }
                }
            }

            return profile;
        }


        // ==========================================
        // UPDATE ADMIN PROFILE
        // ==========================================

        public bool UpdateProfile(
            int userID,
            string fullName,
            string email,
            out string message)
        {
            message = "";

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email))
            {
                message = "Name and email address are required.";
                return false;
            }

            fullName = fullName.Trim();
            email = email.Trim();

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                // Check duplicate email.

                string checkQuery = @"
                    SELECT COUNT(*)
                    FROM Users
                    WHERE Email = @Email
                    AND UserID <> @UserID;";

                using (MySqlCommand checkCommand =
                    new MySqlCommand(checkQuery, connection))
                {
                    checkCommand.Parameters.AddWithValue(
                        "@Email", email);

                    checkCommand.Parameters.AddWithValue(
                        "@UserID", userID);

                    int count = Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                    if (count > 0)
                    {
                        message =
                            "This email address is already registered.";

                        return false;
                    }
                }

                // Update administrator information.

                string updateQuery = @"
                    UPDATE Users
                    SET FullName = @FullName,
                        Email = @Email
                    WHERE UserID = @UserID
                    AND Role = 'ADMIN';";

                using (MySqlCommand command =
                    new MySqlCommand(updateQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@FullName", fullName);

                    command.Parameters.AddWithValue(
                        "@Email", email);

                    command.Parameters.AddWithValue(
                        "@UserID", userID);

                    int rows = command.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        message = "Profile updated successfully.";
                        return true;
                    }
                }
            }

            message = "Unable to update the administrator profile.";
            return false;
        }


        // ==========================================
        // CHANGE ADMIN PASSWORD
        // ==========================================

        public bool ChangePassword(
            int userID,
            string currentPassword,
            string newPassword,
            out string message)
        {
            message = "";

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrEmpty(newPassword))
            {
                message = "Please complete all password fields.";
                return false;
            }

            if (newPassword.Length < 8)
            {
                message =
                    "New password must contain at least 8 characters.";

                return false;
            }

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                connection.Open();

                // Get current password hash.

                string selectQuery = @"
                    SELECT PasswordHash
                    FROM Users
                    WHERE UserID = @UserID
                    AND Role = 'ADMIN'
                    LIMIT 1;";

                string existingHash = null;

                using (MySqlCommand command =
                    new MySqlCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@UserID", userID);

                    object result = command.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        existingHash = result.ToString();
                    }
                }

                if (string.IsNullOrWhiteSpace(existingHash))
                {
                    message = "Administrator account was not found.";
                    return false;
                }

                // Verify current password using existing PasswordHelper.

                if (!PasswordHelper.VerifyPassword(
                    currentPassword, existingHash))
                {
                    message = "Your current password is incorrect.";
                    return false;
                }

                // Generate new password hash using existing PasswordHelper.

                string newHash =
                    PasswordHelper.HashPassword(newPassword);

                // Update database.

                string updateQuery = @"
                    UPDATE Users
                    SET PasswordHash = @PasswordHash
                    WHERE UserID = @UserID
                    AND Role = 'ADMIN';";

                using (MySqlCommand command =
                    new MySqlCommand(updateQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@PasswordHash", newHash);

                    command.Parameters.AddWithValue(
                        "@UserID", userID);

                    int rows = command.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        message = "Password changed successfully.";
                        return true;
                    }
                }
            }

            message = "Unable to change the password.";
            return false;
        }
    }
}