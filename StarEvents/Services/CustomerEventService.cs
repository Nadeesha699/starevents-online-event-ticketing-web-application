
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class CustomerEventService
    {
        public List<CustomerEventViewModel> GetPublishedEvents(
            string searchTerm = null,
            int? categoryID = null,
            int limit = 0)
        {
            List<CustomerEventViewModel> events =
                new List<CustomerEventViewModel>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        e.EventID,
                        e.EventName,
                        e.Description,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.EventImage,
                        c.CategoryName,
                        v.VenueName,
                        v.Location,
                        v.Address AS VenueAddress,
                        MIN(CASE
                            WHEN t.IsActive = 1
                            AND t.SoldQuantity < t.TotalQuantity
                            THEN t.TicketPrice
                            ELSE NULL
                        END) AS MinimumTicketPrice,
                        COALESCE(SUM(
                            CASE
                                WHEN t.IsActive = 1
                                THEN GREATEST(t.TotalQuantity - t.SoldQuantity, 0)
                                ELSE 0
                            END
                        ), 0) AS AvailableTickets
                    FROM Events e
                    INNER JOIN Categories c
                        ON e.CategoryID = c.CategoryID
                    INNER JOIN Venues v
                        ON e.VenueID = v.VenueID
                    LEFT JOIN Tickets t
                        ON e.EventID = t.EventID
                    WHERE e.EventStatus = 'PUBLISHED'
                      AND e.EventDate >= CURDATE()
                      AND c.IsActive = 1
                      AND v.IsActive = 1
                      AND (
                            @SearchTerm IS NULL
                            OR e.EventName LIKE @SearchPattern
                            OR e.Description LIKE @SearchPattern
                            OR c.CategoryName LIKE @SearchPattern
                            OR v.VenueName LIKE @SearchPattern
                      )
                      AND (
                            @CategoryID IS NULL
                            OR e.CategoryID = @CategoryID
                      )
                    GROUP BY
                        e.EventID,
                        e.EventName,
                        e.Description,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.EventImage,
                        c.CategoryName,
                        v.VenueName,
                        v.Location,
                        v.Address
                    ORDER BY e.EventDate ASC, e.StartTime ASC";

                if (limit > 0)
                    sql += " LIMIT @Limit";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@SearchTerm",
                        string.IsNullOrWhiteSpace(searchTerm)
                            ? (object)DBNull.Value
                            : searchTerm.Trim());

                    cmd.Parameters.AddWithValue(
                        "@SearchPattern",
                        "%" + (searchTerm ?? "").Trim() + "%");

                    cmd.Parameters.AddWithValue(
                        "@CategoryID",
                        categoryID.HasValue
                            ? (object)categoryID.Value
                            : DBNull.Value);

                    if (limit > 0)
                        cmd.Parameters.AddWithValue("@Limit", limit);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CustomerEventViewModel item =
                                new CustomerEventViewModel();

                            item.EventID = Convert.ToInt32(reader["EventID"]);
                            item.EventName = reader["EventName"].ToString();
                            item.Description = reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString();

                            item.EventDate = Convert.ToDateTime(reader["EventDate"]);
                            item.StartTime = TimeSpan.Parse(reader["StartTime"].ToString());
                            item.EndTime = TimeSpan.Parse(reader["EndTime"].ToString());

                            item.CategoryName = reader["CategoryName"].ToString();
                            item.VenueName = reader["VenueName"].ToString();
                            item.Location = reader["Location"].ToString();

                            item.VenueAddress = reader["VenueAddress"] == DBNull.Value
                                ? ""
                                : reader["VenueAddress"].ToString();

                            if (reader["EventImage"] != DBNull.Value)
                            {
                                item.ImageBase64 = Convert.ToBase64String(
                                    (byte[])reader["EventImage"]);
                            }

                            item.MinimumTicketPrice =
                                reader["MinimumTicketPrice"] == DBNull.Value
                                ? (decimal?)null
                                : Convert.ToDecimal(reader["MinimumTicketPrice"]);

                            item.AvailableTickets =
                                Convert.ToInt32(reader["AvailableTickets"]);

                            events.Add(item);
                        }
                    }
                }
            }

            return events;
        }

        public List<CustomerCategoryViewModel> GetCategories()
        {
            List<CustomerCategoryViewModel> categories =
                new List<CustomerCategoryViewModel>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT CategoryID, CategoryName
                    FROM Categories
                    WHERE IsActive = 1
                    ORDER BY CategoryName";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        categories.Add(new CustomerCategoryViewModel
                        {
                            CategoryID = Convert.ToInt32(reader["CategoryID"]),
                            CategoryName = reader["CategoryName"].ToString()
                        });
                    }
                }
            }

            return categories;
        }

        public CustomerEventViewModel GetEventDetails(int eventID)
        {
            CustomerEventViewModel item = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        e.EventID,
                        e.EventName,
                        e.Description,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.EventImage,
                        c.CategoryName,
                        v.VenueName,
                        v.Location,
                        v.Address AS VenueAddress,
                        MIN(CASE
                            WHEN t.IsActive = 1
                            AND t.SoldQuantity < t.TotalQuantity
                            THEN t.TicketPrice
                            ELSE NULL
                        END) AS MinimumTicketPrice,
                        COALESCE(SUM(
                            CASE
                                WHEN t.IsActive = 1
                                THEN GREATEST(t.TotalQuantity - t.SoldQuantity, 0)
                                ELSE 0
                            END
                        ), 0) AS AvailableTickets
                    FROM Events e
                    INNER JOIN Categories c
                        ON e.CategoryID = c.CategoryID
                    INNER JOIN Venues v
                        ON e.VenueID = v.VenueID
                    LEFT JOIN Tickets t
                        ON e.EventID = t.EventID
                    WHERE e.EventID = @EventID
                      AND e.EventStatus = 'PUBLISHED'
                      AND e.EventDate >= CURDATE()
                      AND c.IsActive = 1
                      AND v.IsActive = 1
                    GROUP BY
                        e.EventID,
                        e.EventName,
                        e.Description,
                        e.EventDate,
                        e.StartTime,
                        e.EndTime,
                        e.EventImage,
                        c.CategoryName,
                        v.VenueName,
                        v.Location,
                        v.Address";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@EventID", eventID);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            item = new CustomerEventViewModel
                            {
                                EventID = Convert.ToInt32(reader["EventID"]),
                                EventName = reader["EventName"].ToString(),
                                Description = reader["Description"] == DBNull.Value
                                    ? ""
                                    : reader["Description"].ToString(),
                                EventDate = Convert.ToDateTime(reader["EventDate"]),
                                StartTime = TimeSpan.Parse(reader["StartTime"].ToString()),
                                EndTime = TimeSpan.Parse(reader["EndTime"].ToString()),
                                CategoryName = reader["CategoryName"].ToString(),
                                VenueName = reader["VenueName"].ToString(),
                                Location = reader["Location"].ToString(),
                                VenueAddress = reader["VenueAddress"] == DBNull.Value
                                    ? ""
                                    : reader["VenueAddress"].ToString(),
                                MinimumTicketPrice =
                                    reader["MinimumTicketPrice"] == DBNull.Value
                                    ? (decimal?)null
                                    : Convert.ToDecimal(reader["MinimumTicketPrice"]),
                                AvailableTickets =
                                    Convert.ToInt32(reader["AvailableTickets"])
                            };

                            if (reader["EventImage"] != DBNull.Value)
                            {
                                item.ImageBase64 = Convert.ToBase64String(
                                    (byte[])reader["EventImage"]);
                            }
                        }
                    }
                }
            }

            return item;
        }
    }
}
