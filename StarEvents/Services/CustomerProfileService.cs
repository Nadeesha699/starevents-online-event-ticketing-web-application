
using System;
using MySql.Data.MySqlClient;
using StarEvents.Models;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class CustomerProfileService
    {
        // GET CUSTOMER PROFILE

        public CustomerProfileViewModel GetCustomerProfile(int userID)
        {
            CustomerProfileViewModel model = null;

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT
                        c.CustomerID,
                        u.UserID,
                        u.FullName,
                        u.Email,
                        c.Phone,
                        c.Address,
                        c.LoyaltyBalance
                    FROM customers c
                    INNER JOIN users u ON c.UserID = u.UserID
                    WHERE u.UserID = @UserID
                    AND u.Role = 'CUSTOMER'
                    AND u.IsActive = 1
                    LIMIT 1";

                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userID);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new CustomerProfileViewModel
                            {
                                CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                UserID = Convert.ToInt32(reader["UserID"]),
                                FullName = reader["FullName"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),

                                Address = reader["Address"] == DBNull.Value
                                    ? ""
                                    : reader["Address"].ToString(),

                                LoyaltyBalance = Convert.ToInt32(reader["LoyaltyBalance"])
                            };
                        }
                    }
                }
            }

            return model;
        }


        // CHECK WHETHER EMAIL IS ALREADY USED

        public bool IsEmailAlreadyUsed(string email, int userID)
        {
            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT COUNT(*)
                    FROM users
                    WHERE Email = @Email
                    AND UserID <> @UserID";

                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Email", email.Trim());
                    command.Parameters.AddWithValue("@UserID", userID);

                    int count = Convert.ToInt32(command.ExecuteScalar());

                    return count > 0;
                }
            }
        }


        // UPDATE CUSTOMER PROFILE

        public bool UpdateCustomerProfile(
            int userID,
            CustomerProfileViewModel model,
            out string message)
        {
            message = "";

            if (model == null)
            {
                message = "Invalid profile information.";
                return false;
            }

            if (IsEmailAlreadyUsed(model.Email, userID))
            {
                message = "This email address is already registered.";
                return false;
            }

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            {
                connection.Open();

                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // UPDATE USERS TABLE

                        string userQuery = @"
                            UPDATE users
                            SET
                                FullName = @FullName,
                                Email = @Email
                            WHERE UserID = @UserID
                            AND Role = 'CUSTOMER'";

                        using (MySqlCommand command =
                            new MySqlCommand(userQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue(
                                "@FullName", model.FullName.Trim());

                            command.Parameters.AddWithValue(
                                "@Email", model.Email.Trim());

                            command.Parameters.AddWithValue(
                                "@UserID", userID);

                            int affected = command.ExecuteNonQuery();

                            if (affected == 0)
                            {
                                // Check that the customer account exists.
                                string checkQuery = @"
                                    SELECT COUNT(*)
                                    FROM users
                                    WHERE UserID = @UserID
                                    AND Role = 'CUSTOMER'";

                                using (MySqlCommand checkCommand =
                                    new MySqlCommand(checkQuery, connection, transaction))
                                {
                                    checkCommand.Parameters.AddWithValue("@UserID", userID);

                                    if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
                                    {
                                        throw new Exception("Customer account was not found.");
                                    }
                                }
                            }
                        }


                        // UPDATE CUSTOMERS TABLE

                        string customerQuery = @"
                            UPDATE customers
                            SET
                                Phone = @Phone,
                                Address = @Address
                            WHERE UserID = @UserID";

                        using (MySqlCommand command =
                            new MySqlCommand(customerQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue(
                                "@Phone", model.Phone.Trim());

                            command.Parameters.AddWithValue(
                                "@Address",
                                string.IsNullOrWhiteSpace(model.Address)
                                    ? (object)DBNull.Value
                                    : model.Address.Trim());

                            command.Parameters.AddWithValue("@UserID", userID);

                            int affected = command.ExecuteNonQuery();

                            if (affected == 0)
                            {
                                throw new Exception("Customer details could not be updated.");
                            }
                        }

                        transaction.Commit();

                        message = "Your profile has been updated successfully.";
                        return true;
                    }
                    catch (MySqlException ex)
                    {
                        transaction.Rollback();

                        if (ex.Number == 1062)
                        {
                            message = "This email address is already registered.";
                        }
                        else
                        {
                            message = "Unable to update your profile. Please try again.";
                        }

                        return false;
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();

                        message = "Unable to update your profile. Please try again.";
                        return false;
                    }
                }
            }
        }


        // CHANGE CUSTOMER PASSWORD

        public bool ChangeCustomerPassword(
            int userID,
            string currentPassword,
            string newPassword,
            out string message)
        {
            message = "";

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword))
            {
                message = "Please complete all password fields.";
                return false;
            }

            if (newPassword.Length < 8)
            {
                message = "The new password must contain at least 8 characters.";
                return false;
            }

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT PasswordHash
                    FROM users
                    WHERE UserID = @UserID
                    AND Role = 'CUSTOMER'
                    AND IsActive = 1
                    LIMIT 1";

                string storedPasswordHash = null;

                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userID);

                    object result = command.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        storedPasswordHash = result.ToString();
                    }
                }

                if (string.IsNullOrEmpty(storedPasswordHash))
                {
                    message = "Customer account was not found.";
                    return false;
                }

                // VERIFY CURRENT PASSWORD

                if (!PasswordHelper.VerifyPassword(
                    currentPassword, storedPasswordHash))
                {
                    message = "Your current password is incorrect.";
                    return false;
                }

                if (PasswordHelper.VerifyPassword(
                    newPassword, storedPasswordHash))
                {
                    message = "Your new password must be different from your current password.";
                    return false;
                }

                // HASH NEW PASSWORD USING EXISTING PASSWORD HELPER

                string newPasswordHash =
                    PasswordHelper.HashPassword(newPassword);

                string updateQuery = @"
                    UPDATE users
                    SET PasswordHash = @PasswordHash
                    WHERE UserID = @UserID
                    AND Role = 'CUSTOMER'";

                using (MySqlCommand command =
                    new MySqlCommand(updateQuery, connection))
                {
                    command.Parameters.AddWithValue(
                        "@PasswordHash", newPasswordHash);

                    command.Parameters.AddWithValue("@UserID", userID);

                    int affected = command.ExecuteNonQuery();

                    if (affected > 0)
                    {
                        message = "Your password has been changed successfully.";
                        return true;
                    }
                }
            }

            message = "Unable to change your password. Please try again.";
            return false;
        }
    }
}
