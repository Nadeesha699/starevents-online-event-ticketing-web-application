
using System;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class OrganizerProfileService
    {
        public OrganizerProfileViewModel GetProfile(int userId)
        {
            OrganizerProfileViewModel profile = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT UserID, FullName, Email, Role
                    FROM Users
                    WHERE UserID = @UserID
                    AND Role = 'ORGANIZER'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            profile = new OrganizerProfileViewModel
                            {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                FullName = reader["FullName"].ToString(),
                                Email = reader["Email"].ToString(),
                                Role = reader["Role"].ToString()
                            };
                        }
                    }
                }
            }

            return profile;
        }

        public bool IsEmailAlreadyUsed(string email, int userId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT COUNT(*)
                    FROM Users
                    WHERE Email = @Email
                    AND UserID <> @UserID";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public bool UpdateProfile(OrganizerProfileViewModel model)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    UPDATE Users
                    SET FullName = @FullName,
                        Email = @Email
                    WHERE UserID = @UserID
                    AND Role = 'ORGANIZER'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@FullName", model.FullName);
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@UserID", model.UserID);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public string GetPasswordHash(int userId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT PasswordHash
                    FROM Users
                    WHERE UserID = @UserID
                    AND Role = 'ORGANIZER'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    object result = cmd.ExecuteScalar();

                    return result == null || result == DBNull.Value
                        ? null
                        : result.ToString();
                }
            }
        }

        public bool UpdatePassword(int userId, string newPasswordHash)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    UPDATE Users
                    SET PasswordHash = @PasswordHash
                    WHERE UserID = @UserID
                    AND Role = 'ORGANIZER'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@PasswordHash", newPasswordHash);

                    cmd.Parameters.AddWithValue("@UserID", userId);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}
