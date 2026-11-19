
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using System.Web.Mvc;
using StarEvents.Models;
using StarEvents.Database;

namespace StarEvents.Services
{
    public class OrganizerTicketService
    {
        public OrganizerTicketPageViewModel GetManageTickets(
            int organizerID, int? eventID)
        {
            OrganizerTicketPageViewModel model =
                new OrganizerTicketPageViewModel();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string eventSql = @"
                    SELECT EventID, EventName
                    FROM events
                    WHERE OrganizerID = @OrganizerID
                    ORDER BY EventDate DESC";

                using (MySqlCommand cmd = new MySqlCommand(eventSql, con))
                {
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            model.Events.Add(new SelectListItem
                            {
                                Value = dr["EventID"].ToString(),
                                Text = dr["EventName"].ToString(),
                                Selected = eventID.HasValue &&
                                    Convert.ToInt32(dr["EventID"]) == eventID.Value
                            });
                        }
                    }
                }

                string ticketSql = @"
                    SELECT
                        t.TicketID,
                        t.EventID,
                        e.EventName,
                        t.TicketType,
                        t.Description,
                        t.TicketPrice,
                        t.TotalQuantity,
                        t.SoldQuantity,
                        t.IsActive
                    FROM tickets t
                    INNER JOIN events e ON e.EventID = t.EventID
                    WHERE e.OrganizerID = @OrganizerID";

                if (eventID.HasValue && eventID.Value > 0)
                {
                    ticketSql += " AND t.EventID = @EventID";
                }

                ticketSql += " ORDER BY e.EventDate DESC, t.TicketID DESC";

                using (MySqlCommand cmd = new MySqlCommand(ticketSql, con))
                {
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                    if (eventID.HasValue && eventID.Value > 0)
                    {
                        cmd.Parameters.AddWithValue("@EventID", eventID.Value);
                    }

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            OrganizerTicketViewModel ticket =
                                new OrganizerTicketViewModel();

                            ticket.TicketID = Convert.ToInt32(dr["TicketID"]);
                            ticket.EventID = Convert.ToInt32(dr["EventID"]);
                            ticket.EventName = dr["EventName"].ToString();
                            ticket.TicketType = dr["TicketType"].ToString();
                            ticket.Description = dr["Description"] == DBNull.Value
                                ? ""
                                : dr["Description"].ToString();
                            ticket.TicketPrice = Convert.ToDecimal(dr["TicketPrice"]);
                            ticket.TotalQuantity = Convert.ToInt32(dr["TotalQuantity"]);
                            ticket.SoldQuantity = Convert.ToInt32(dr["SoldQuantity"]);
                            ticket.IsActive = Convert.ToBoolean(dr["IsActive"]);

                            model.Tickets.Add(ticket);

                            model.TotalQuantity += ticket.TotalQuantity;
                            model.SoldQuantity += ticket.SoldQuantity;

                            if (ticket.IsActive)
                            {
                                model.ActiveTicketTypes++;
                            }
                        }
                    }
                }
            }

            model.TotalTicketTypes = model.Tickets.Count;

            return model;
        }

        public List<SelectListItem> GetOrganizerEvents(int organizerID)
        {
            List<SelectListItem> events = new List<SelectListItem>();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT EventID, EventName
                    FROM events
                    WHERE OrganizerID = @OrganizerID
                    ORDER BY EventDate DESC";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            events.Add(new SelectListItem
                            {
                                Value = dr["EventID"].ToString(),
                                Text = dr["EventName"].ToString()
                            });
                        }
                    }
                }
            }

            return events;
        }

        public bool CreateTicket(
            int organizerID,
            OrganizerTicketFormViewModel model,
            out string message)
        {
            message = "";

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (MySqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        if (!OrganizerOwnsEvent(
                            con, transaction, organizerID, model.EventID))
                        {
                            message = "You cannot create tickets for this event.";
                            transaction.Rollback();
                            return false;
                        }

                        if (TicketTypeExists(
                            con, transaction, model.EventID,
                            model.TicketType, 0))
                        {
                            message = "This ticket type already exists for this event.";
                            transaction.Rollback();
                            return false;
                        }

                        string sql = @"
                            INSERT INTO tickets
                            (
                                EventID, TicketType, Description,
                                TicketPrice, TotalQuantity,
                                SoldQuantity, IsActive
                            )
                            VALUES
                            (
                                @EventID, @TicketType, @Description,
                                @TicketPrice, @TotalQuantity,
                                0, 1
                            )";

                        using (MySqlCommand cmd =
                            new MySqlCommand(sql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@EventID", model.EventID);
                            cmd.Parameters.AddWithValue("@TicketType", model.TicketType.Trim());
                            cmd.Parameters.AddWithValue("@Description",
                                string.IsNullOrWhiteSpace(model.Description)
                                    ? (object)DBNull.Value
                                    : model.Description.Trim());
                            cmd.Parameters.AddWithValue("@TicketPrice", model.TicketPrice);
                            cmd.Parameters.AddWithValue("@TotalQuantity", model.TotalQuantity);

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        message = "Ticket type created successfully.";
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        message = "Unable to create the ticket type. Please try again.";
                        return false;
                    }
                }
            }
        }

        public OrganizerTicketFormViewModel GetTicketForEdit(
            int organizerID, int ticketID)
        {
            OrganizerTicketFormViewModel model = null;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        t.TicketID,
                        t.EventID,
                        t.TicketType,
                        t.Description,
                        t.TicketPrice,
                        t.TotalQuantity,
                        t.SoldQuantity
                    FROM tickets t
                    INNER JOIN events e ON e.EventID = t.EventID
                    WHERE t.TicketID = @TicketID
                      AND e.OrganizerID = @OrganizerID
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@TicketID", ticketID);
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            model = new OrganizerTicketFormViewModel
                            {
                                TicketID = Convert.ToInt32(dr["TicketID"]),
                                EventID = Convert.ToInt32(dr["EventID"]),
                                TicketType = dr["TicketType"].ToString(),
                                Description = dr["Description"] == DBNull.Value
                                    ? ""
                                    : dr["Description"].ToString(),
                                TicketPrice = Convert.ToDecimal(dr["TicketPrice"]),
                                TotalQuantity = Convert.ToInt32(dr["TotalQuantity"]),
                                SoldQuantity = Convert.ToInt32(dr["SoldQuantity"])
                            };
                        }
                    }
                }
            }

            return model;
        }

        public bool UpdateTicket(
            int organizerID,
            OrganizerTicketFormViewModel model,
            out string message)
        {
            message = "";

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (MySqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        int soldQuantity = 0;
                        int currentEventID = 0;

                        string checkSql = @"
                            SELECT t.EventID, t.SoldQuantity
                            FROM tickets t
                            INNER JOIN events e ON e.EventID = t.EventID
                            WHERE t.TicketID = @TicketID
                              AND e.OrganizerID = @OrganizerID
                            FOR UPDATE";

                        using (MySqlCommand cmd =
                            new MySqlCommand(checkSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@TicketID", model.TicketID);
                            cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                            using (MySqlDataReader dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read())
                                {
                                    message = "Ticket not found or access denied.";
                                    transaction.Rollback();
                                    return false;
                                }

                                currentEventID = Convert.ToInt32(dr["EventID"]);
                                soldQuantity = Convert.ToInt32(dr["SoldQuantity"]);
                            }
                        }

                        if (currentEventID != model.EventID)
                        {
                            message = "You cannot move a ticket type to another event.";
                            transaction.Rollback();
                            return false;
                        }

                        if (model.TotalQuantity < soldQuantity)
                        {
                            message = "Total quantity cannot be less than tickets already sold (" +
                                soldQuantity + ").";
                            transaction.Rollback();
                            return false;
                        }

                        if (TicketTypeExists(
                            con, transaction, model.EventID,
                            model.TicketType, model.TicketID))
                        {
                            message = "Another ticket type with this name already exists.";
                            transaction.Rollback();
                            return false;
                        }

                        string updateSql = @"
                            UPDATE tickets
                            SET TicketType = @TicketType,
                                Description = @Description,
                                TicketPrice = @TicketPrice,
                                TotalQuantity = @TotalQuantity
                            WHERE TicketID = @TicketID";

                        using (MySqlCommand cmd =
                            new MySqlCommand(updateSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@TicketType", model.TicketType.Trim());
                            cmd.Parameters.AddWithValue("@Description",
                                string.IsNullOrWhiteSpace(model.Description)
                                    ? (object)DBNull.Value
                                    : model.Description.Trim());
                            cmd.Parameters.AddWithValue("@TicketPrice", model.TicketPrice);
                            cmd.Parameters.AddWithValue("@TotalQuantity", model.TotalQuantity);
                            cmd.Parameters.AddWithValue("@TicketID", model.TicketID);

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        message = "Ticket details updated successfully.";
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        message = "Unable to update the ticket. Please try again.";
                        return false;
                    }
                }
            }
        }

        public bool ToggleTicketStatus(
            int organizerID, int ticketID, out string message)
        {
            message = "";

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    UPDATE tickets t
                    INNER JOIN events e ON e.EventID = t.EventID
                    SET t.IsActive = CASE
                        WHEN t.IsActive = 1 THEN 0
                        ELSE 1
                    END
                    WHERE t.TicketID = @TicketID
                      AND e.OrganizerID = @OrganizerID";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@TicketID", ticketID);
                    cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                    int rows = cmd.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        message = "Ticket status updated successfully.";
                        return true;
                    }
                }
            }

            message = "Ticket not found or you do not have permission to update it.";
            return false;
        }

        private bool OrganizerOwnsEvent(
            MySqlConnection con,
            MySqlTransaction transaction,
            int organizerID,
            int eventID)
        {
            string sql = @"
                SELECT COUNT(*)
                FROM events
                WHERE EventID = @EventID
                  AND OrganizerID = @OrganizerID";

            using (MySqlCommand cmd = new MySqlCommand(sql, con, transaction))
            {
                cmd.Parameters.AddWithValue("@EventID", eventID);
                cmd.Parameters.AddWithValue("@OrganizerID", organizerID);

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private bool TicketTypeExists(
            MySqlConnection con,
            MySqlTransaction transaction,
            int eventID,
            string ticketType,
            int excludeTicketID)
        {
            string sql = @"
                SELECT COUNT(*)
                FROM tickets
                WHERE EventID = @EventID
                  AND LOWER(TicketType) = LOWER(@TicketType)
                  AND TicketID <> @TicketID";

            using (MySqlCommand cmd = new MySqlCommand(sql, con, transaction))
            {
                cmd.Parameters.AddWithValue("@EventID", eventID);
                cmd.Parameters.AddWithValue("@TicketType", ticketType.Trim());
                cmd.Parameters.AddWithValue("@TicketID", excludeTicketID);

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }
}
