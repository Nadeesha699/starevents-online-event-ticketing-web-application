
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminEventService
    {
        // Get all events with search and status filters
        public List<ManageEventItemViewModel> GetEvents(
            string searchTerm,
            string status)
        {
            List<ManageEventItemViewModel> events =
                new List<ManageEventItemViewModel>();

            string query = @"
                SELECT
                    e.EventID,
                    e.OrganizerID,
                    e.CategoryID,
                    e.VenueID,
                    e.EventName,
                    e.Description,
                    e.EventImage,
                    e.EventDate,
                    e.StartTime,
                    e.EndTime,
                    e.EventStatus,
                    e.CreatedAt,

                    u.FullName AS OrganizerName,
                    o.BusinessName AS OrganizerBusinessName,
                    c.CategoryName,
                    v.VenueName

                FROM Events e

                INNER JOIN Organizers o
                    ON e.OrganizerID = o.OrganizerID

                INNER JOIN Users u
                    ON o.UserID = u.UserID

                INNER JOIN Categories c
                    ON e.CategoryID = c.CategoryID

                INNER JOIN Venues v
                    ON e.VenueID = v.VenueID

                WHERE
                    (@SearchTerm = ''
                     OR e.EventName LIKE @SearchPattern
                     OR o.BusinessName LIKE @SearchPattern
                     OR u.FullName LIKE @SearchPattern)

                    AND
                    (@Status = ''
                     OR e.EventStatus = @Status)

                ORDER BY e.CreatedAt DESC;
            ";

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    string search = searchTerm ?? "";
                    string selectedStatus = status ?? "";

                    command.Parameters.AddWithValue(
                        "@SearchTerm", search);

                    command.Parameters.AddWithValue(
                        "@SearchPattern", "%" + search + "%");

                    command.Parameters.AddWithValue(
                        "@Status", selectedStatus);

                    connection.Open();

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ManageEventItemViewModel item =
                                new ManageEventItemViewModel();

                            item.EventID =
                                Convert.ToInt32(reader["EventID"]);

                            item.OrganizerID =
                                Convert.ToInt32(reader["OrganizerID"]);

                            item.CategoryID =
                                Convert.ToInt32(reader["CategoryID"]);

                            item.VenueID =
                                Convert.ToInt32(reader["VenueID"]);

                            item.EventName =
                                reader["EventName"].ToString();

                            item.Description =
                                reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString();

                            // Retrieve BLOB image as byte[]
                            item.EventImage =
                                reader["EventImage"] == DBNull.Value
                                ? null
                                : (byte[])reader["EventImage"];

                            item.OrganizerName =
                                reader["OrganizerName"].ToString();

                            item.OrganizerBusinessName =
                                reader["OrganizerBusinessName"].ToString();

                            item.CategoryName =
                                reader["CategoryName"].ToString();

                            item.VenueName =
                                reader["VenueName"].ToString();

                            item.EventDate =
                                Convert.ToDateTime(reader["EventDate"]);

                            item.StartTime =
                                reader["StartTime"].ToString();

                            item.EndTime =
                                reader["EndTime"].ToString();

                            item.EventStatus =
                                reader["EventStatus"].ToString();

                            item.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            events.Add(item);
                        }
                    }
                }
            }

            return events;
        }

        // Get all available event statuses
        public List<string> GetEventStatuses()
        {
            List<string> statuses = new List<string>();

            string query = @"
                SELECT 'DRAFT' AS EventStatus
                UNION ALL
                SELECT 'PUBLISHED'
                UNION ALL
                SELECT 'CANCELLED'
                UNION ALL
                SELECT 'COMPLETED'
                ORDER BY EventStatus;
            ";

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    connection.Open();

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            statuses.Add(
                                reader["EventStatus"].ToString());
                        }
                    }
                }
            }

            return statuses;
        }

        // Get event statistics
        public void GetEventStatistics(
            out int total,
            out int draft,
            out int published,
            out int cancelled)
        {
            total = 0;
            draft = 0;
            published = 0;
            cancelled = 0;

            string query = @"
                SELECT
                    COUNT(*) AS TotalEvents,
                    SUM(EventStatus = 'DRAFT') AS DraftEvents,
                    SUM(EventStatus = 'PUBLISHED') AS PublishedEvents,
                    SUM(EventStatus = 'CANCELLED') AS CancelledEvents
                FROM Events;
            ";

            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    connection.Open();

                    using (MySqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            total = Convert.ToInt32(reader["TotalEvents"]);

                            draft = reader["DraftEvents"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["DraftEvents"]);

                            published = reader["PublishedEvents"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["PublishedEvents"]);

                            cancelled = reader["CancelledEvents"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["CancelledEvents"]);
                        }
                    }
                }
            }
        }

        // Publish only draft events
        public bool PublishEvent(int eventID)
        {
            string query = @"
                UPDATE Events
                SET EventStatus = 'PUBLISHED'
                WHERE EventID = @EventID
                  AND EventStatus = 'DRAFT';
            ";

            return ExecuteStatusUpdate(query, eventID);
        }

        // Cancel draft or published events
        public bool CancelEvent(int eventID)
        {
            string query = @"
                UPDATE Events
                SET EventStatus = 'CANCELLED'
                WHERE EventID = @EventID
                  AND EventStatus IN ('DRAFT', 'PUBLISHED');
            ";

            return ExecuteStatusUpdate(query, eventID);
        }

        private bool ExecuteStatusUpdate(string query, int eventID)
        {
            using (MySqlConnection connection =
                DatabaseConnection.GetConnection())
            {
                using (MySqlCommand command =
                    new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@EventID", eventID);

                    connection.Open();

                    return command.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}
