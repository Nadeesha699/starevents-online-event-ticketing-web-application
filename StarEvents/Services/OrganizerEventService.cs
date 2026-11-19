
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;
using System.Web.Mvc;

namespace StarEvents.Services
{
    public class OrganizerEventService
    {
        // --------------------------------------------------
        // GET ORGANIZER EVENTS
        // --------------------------------------------------

        public List<OrganizerEventViewModel> GetOrganizerEvents(int organizerId)
        {
            List<OrganizerEventViewModel> events =
                new List<OrganizerEventViewModel>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
                    SELECT
                        e.EventID,
                        e.OrganizerID,
                        e.EventName,
                        e.Description,
                        e.EventImage,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.CategoryID,
                        e.VenueID,
                        e.EventStatus,
                        e.CreatedAt,
                        c.CategoryName,
                        v.VenueName,
                        v.Location AS VenueLocation
                    FROM Events e
                    LEFT JOIN Categories c
                        ON e.CategoryID = c.CategoryID
                    LEFT JOIN Venues v
                        ON e.VenueID = v.VenueID
                    WHERE e.OrganizerID = @OrganizerID
                    ORDER BY e.CreatedAt DESC";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerId);

                    con.Open();

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            events.Add(MapEvent(reader));
                        }
                    }
                }
            }

            return events;
        }

        // --------------------------------------------------
        // GET SINGLE ORGANIZER EVENT
        // --------------------------------------------------

        public OrganizerEventViewModel GetEvent(int eventId, int organizerId)
        {
            OrganizerEventViewModel model = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
                    SELECT
                        e.EventID,
                        e.OrganizerID,
                        e.EventName,
                        e.Description,
                        e.EventImage,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.CategoryID,
                        e.VenueID,
                        e.EventStatus,
                        e.CreatedAt,
                        c.CategoryName,
                        v.VenueName,
                        v.Location AS VenueLocation
                    FROM Events e
                    LEFT JOIN Categories c
                        ON e.CategoryID = c.CategoryID
                    LEFT JOIN Venues v
                        ON e.VenueID = v.VenueID
                    WHERE e.EventID = @EventID
                      AND e.OrganizerID = @OrganizerID
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@EventID", eventId);
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerId);

                    con.Open();

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = MapEvent(reader);
                        }
                    }
                }
            }

            return model;
        }

        // --------------------------------------------------
        // MAP DATABASE RECORD TO VIEW MODEL
        // --------------------------------------------------

        private OrganizerEventViewModel MapEvent(MySqlDataReader reader)
        {
            return new OrganizerEventViewModel
            {
                EventID = Convert.ToInt32(reader["EventID"]),

                OrganizerID = Convert.ToInt32(reader["OrganizerID"]),

                EventName = reader["EventName"].ToString(),

                Description = reader["Description"] == DBNull.Value
                    ? ""
                    : reader["Description"].ToString(),

                EventImage = reader["EventImage"] == DBNull.Value
                    ? null
                    : (byte[])reader["EventImage"],

                EventDate = Convert.ToDateTime(reader["EventDate"]),

                StartTime = (TimeSpan)reader["StartTime"],

                EndTime = (TimeSpan)reader["EndTime"],

                CategoryID = Convert.ToInt32(reader["CategoryID"]),

                VenueID = Convert.ToInt32(reader["VenueID"]),

                CategoryName = reader["CategoryName"] == DBNull.Value
                    ? ""
                    : reader["CategoryName"].ToString(),

                VenueName = reader["VenueName"] == DBNull.Value
                    ? ""
                    : reader["VenueName"].ToString(),

                VenueLocation = reader["VenueLocation"] == DBNull.Value
                    ? ""
                    : reader["VenueLocation"].ToString(),

                EventStatus = reader["EventStatus"].ToString(),

                CreatedAt = reader["CreatedAt"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(reader["CreatedAt"])
            };
        }

        // --------------------------------------------------
        // GET CATEGORY AND VENUE DROPDOWNS
        // --------------------------------------------------

        public void GetDropdowns(OrganizerEventViewModel model)
        {
            model.Categories = new List<SelectListItem>();
            model.Venues = new List<SelectListItem>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                // Categories
                string categoryQuery = @"
                    SELECT CategoryID, CategoryName
                    FROM Categories
                    WHERE IsActive = 1
                    ORDER BY CategoryName";

                using (MySqlCommand cmd =
                    new MySqlCommand(categoryQuery, con))
                {
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Categories.Add(new SelectListItem
                            {
                                Value = reader["CategoryID"].ToString(),
                                Text = reader["CategoryName"].ToString()
                            });
                        }
                    }
                }

                // Venues
                string venueQuery = @"
                    SELECT VenueID, VenueName
                    FROM Venues
                    WHERE IsActive = 1
                    ORDER BY VenueName";

                using (MySqlCommand cmd =
                    new MySqlCommand(venueQuery, con))
                {
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Venues.Add(new SelectListItem
                            {
                                Value = reader["VenueID"].ToString(),
                                Text = reader["VenueName"].ToString()
                            });
                        }
                    }
                }
            }
        }

        // --------------------------------------------------
        // CREATE EVENT
        // --------------------------------------------------

        public bool CreateEvent(
            OrganizerEventViewModel model,
            int organizerId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
                    INSERT INTO Events
                    (
                        OrganizerID,
                        CategoryID,
                        VenueID,
                        EventName,
                        Description,
                        EventImage,
                        EventDate,
                        StartTime,
                        EndTime,
                        EventStatus,
                        CreatedAt
                    )
                    VALUES
                    (
                        @OrganizerID,
                        @CategoryID,
                        @VenueID,
                        @EventName,
                        @Description,
                        @EventImage,
                        @EventDate,
                        @StartTime,
                        @EndTime,
                        'DRAFT',
                        NOW()
                    )";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    AddEventParameters(cmd, model);

                    cmd.Parameters.AddWithValue(
                        "@OrganizerID", organizerId);

                    con.Open();

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // --------------------------------------------------
        // UPDATE EVENT
        // Only draft events can be edited.
        // --------------------------------------------------

        public bool UpdateEvent(
            OrganizerEventViewModel model,
            int organizerId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
                    UPDATE Events
                    SET
                        CategoryID = @CategoryID,
                        VenueID = @VenueID,
                        EventName = @EventName,
                        Description = @Description,
                        EventImage = IFNULL(@EventImage, EventImage),
                        EventDate = @EventDate,
                        StartTime = @StartTime,
                        EndTime = @EndTime
                    WHERE EventID = @EventID
                      AND OrganizerID = @OrganizerID
                      AND EventStatus = 'DRAFT'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    AddEventParameters(cmd, model);

                    cmd.Parameters.AddWithValue(
                        "@EventID", model.EventID);

                    cmd.Parameters.AddWithValue(
                        "@OrganizerID", organizerId);

                    con.Open();

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // --------------------------------------------------
        // EVENT STATUS UPDATE
        // Only DRAFT -> PUBLISHED or DRAFT -> CANCELLED.
        // --------------------------------------------------

        public bool UpdateEventStatus(
            int eventId,
            int organizerId,
            string status)
        {
            if (status != "PUBLISHED" && status != "CANCELLED")
            {
                return false;
            }

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
                    UPDATE Events
                    SET EventStatus = @EventStatus
                    WHERE EventID = @EventID
                      AND OrganizerID = @OrganizerID
                      AND EventStatus = 'DRAFT'";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@EventStatus", status);
                    cmd.Parameters.AddWithValue("@EventID", eventId);
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerId);

                    con.Open();

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // --------------------------------------------------
        // EVENT PARAMETERS
        // --------------------------------------------------

        private void AddEventParameters(
            MySqlCommand cmd,
            OrganizerEventViewModel model)
        {
            cmd.Parameters.AddWithValue(
                "@CategoryID", model.CategoryID);

            cmd.Parameters.AddWithValue(
                "@VenueID", model.VenueID);

            cmd.Parameters.AddWithValue(
                "@EventName", model.EventName);

            cmd.Parameters.AddWithValue(
                "@Description",
                string.IsNullOrWhiteSpace(model.Description)
                    ? (object)DBNull.Value
                    : model.Description);

            cmd.Parameters.AddWithValue(
                "@EventImage",
                model.EventImage == null
                    ? (object)DBNull.Value
                    : model.EventImage);

            cmd.Parameters.AddWithValue(
                "@EventDate", model.EventDate.Date);

            cmd.Parameters.AddWithValue(
                "@StartTime", model.StartTime);

            cmd.Parameters.AddWithValue(
                "@EndTime", model.EndTime);
        }


        // --------------------------------------------------
        // GET ORGANIZER ID USING LOGGED-IN USER ID
        // --------------------------------------------------

        public int GetOrganizerID(int userId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                string query = @"
            SELECT OrganizerID
            FROM Organizers
            WHERE UserID = @UserID
            LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    con.Open();

                    object result = cmd.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                    {
                        return 0;
                    }

                    return Convert.ToInt32(result);
                }
            }
        }

        public bool CompleteEvent(int eventId, int organizerId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
            UPDATE Events
            SET EventStatus = 'COMPLETED'
            WHERE EventID = @EventID
              AND OrganizerID = @OrganizerID
              AND EventStatus = 'PUBLISHED'
              AND (
                    EventDate < CURDATE()
                    OR (
                        EventDate = CURDATE()
                        AND EndTime < CURTIME()
                    )
                  );";

                using (MySqlCommand cmd = new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@EventID", eventId);
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerId);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

    }
}
