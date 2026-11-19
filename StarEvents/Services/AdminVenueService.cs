
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminVenueService
    {
        // Get all venues with optional search
        public List<VenueItemViewModel> GetVenues(string searchTerm)
        {
            List<VenueItemViewModel> venues = new List<VenueItemViewModel>();

            string query = @"
                SELECT VenueID, VenueName, Location, Address,
                       Capacity, Description, IsActive, CreatedAt
                FROM Venues
                WHERE
                    (@SearchTerm = ''
                    OR VenueName LIKE @SearchPattern
                    OR Location LIKE @SearchPattern
                    OR Address LIKE @SearchPattern)
                ORDER BY CreatedAt DESC;";

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            using (MySqlCommand command = new MySqlCommand(query, connection))
            {
                string search = searchTerm ?? "";

                command.Parameters.AddWithValue("@SearchTerm", search);
                command.Parameters.AddWithValue("@SearchPattern", "%" + search + "%");

                connection.Open();

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        VenueItemViewModel venue = new VenueItemViewModel
                        {
                            VenueID = Convert.ToInt32(reader["VenueID"]),
                            VenueName = reader["VenueName"].ToString(),
                            Location = reader["Location"].ToString(),
                            Address = reader["Address"] == DBNull.Value
                                ? ""
                                : reader["Address"].ToString(),
                            Capacity = Convert.ToInt32(reader["Capacity"]),
                            Description = reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString(),
                            IsActive = Convert.ToBoolean(reader["IsActive"]),
                            CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
                        };

                        venues.Add(venue);
                    }
                }
            }

            return venues;
        }

        // Get venue statistics
        public void GetVenueStatistics(
            out int total,
            out int active,
            out int inactive)
        {
            total = 0;
            active = 0;
            inactive = 0;

            string query = @"
                SELECT
                    COUNT(*) AS TotalVenues,
                    COALESCE(SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END), 0) AS ActiveVenues,
                    COALESCE(SUM(CASE WHEN IsActive = 0 THEN 1 ELSE 0 END), 0) AS InactiveVenues
                FROM Venues;";

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            using (MySqlCommand command = new MySqlCommand(query, connection))
            {
                connection.Open();

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        total = Convert.ToInt32(reader["TotalVenues"]);
                        active = Convert.ToInt32(reader["ActiveVenues"]);
                        inactive = Convert.ToInt32(reader["InactiveVenues"]);
                    }
                }
            }
        }

        // Add venue
        public bool AddVenue(VenueItemViewModel venue)
        {
            string query = @"
                INSERT INTO Venues
                (VenueName, Location, Address, Capacity, Description, IsActive)
                VALUES
                (@VenueName, @Location, @Address, @Capacity, @Description, 1);";

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            using (MySqlCommand command = new MySqlCommand(query, connection))
            {
                AddVenueParameters(command, venue);

                connection.Open();
                return command.ExecuteNonQuery() > 0;
            }
        }

        // Update venue
        public bool UpdateVenue(VenueItemViewModel venue)
        {
            string query = @"
                UPDATE Venues
                SET VenueName = @VenueName,
                    Location = @Location,
                    Address = @Address,
                    Capacity = @Capacity,
                    Description = @Description
                WHERE VenueID = @VenueID;";

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            using (MySqlCommand command = new MySqlCommand(query, connection))
            {
                AddVenueParameters(command, venue);
                command.Parameters.AddWithValue("@VenueID", venue.VenueID);

                connection.Open();
                return command.ExecuteNonQuery() > 0;
            }
        }

        // Activate or deactivate venue
        public bool ToggleVenueStatus(int venueID)
        {
            string query = @"
                UPDATE Venues
                SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END
                WHERE VenueID = @VenueID;";

            using (MySqlConnection connection = DatabaseConnection.GetConnection())
            using (MySqlCommand command = new MySqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@VenueID", venueID);

                connection.Open();
                return command.ExecuteNonQuery() > 0;
            }
        }

        private void AddVenueParameters(
            MySqlCommand command,
            VenueItemViewModel venue)
        {
            command.Parameters.AddWithValue("@VenueName", venue.VenueName.Trim());
            command.Parameters.AddWithValue("@Location", venue.Location.Trim());
            command.Parameters.AddWithValue("@Address",
                string.IsNullOrWhiteSpace(venue.Address)
                    ? (object)DBNull.Value
                    : venue.Address.Trim());

            command.Parameters.AddWithValue("@Capacity", venue.Capacity);
            command.Parameters.AddWithValue("@Description",
                string.IsNullOrWhiteSpace(venue.Description)
                    ? (object)DBNull.Value
                    : venue.Description.Trim());

        }
    }
}
