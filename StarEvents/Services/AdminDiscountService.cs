
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminDiscountService
    {
        public List<AdminDiscountViewModel> GetAllDiscounts(
            string searchTerm = null,
            string statusFilter = null)
        {
            List<AdminDiscountViewModel> discounts =
                new List<AdminDiscountViewModel>();

            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT
                        DiscountID,
                        DiscountCode,
                        Description,
                        DiscountType,
                        DiscountValue,
                        StartDate,
                        EndDate,
                        MaxUses,
                        UsedCount,
                        IsActive,
                        CreatedAt
                    FROM Discounts
                    WHERE
                        (@Search = ''
                        OR DiscountCode LIKE CONCAT('%', @Search, '%')
                        OR Description LIKE CONCAT('%', @Search, '%'))
                    ORDER BY CreatedAt DESC";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@Search",
                        searchTerm ?? "");

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            AdminDiscountViewModel item =
                                new AdminDiscountViewModel();

                            item.DiscountID =
                                Convert.ToInt32(reader["DiscountID"]);

                            item.DiscountCode =
                                reader["DiscountCode"].ToString();

                            item.Description =
                                reader["Description"] == DBNull.Value
                                ? ""
                                : reader["Description"].ToString();

                            item.DiscountType =
                                reader["DiscountType"].ToString();

                            item.DiscountValue =
                                Convert.ToDecimal(reader["DiscountValue"]);

                            item.StartDate =
                                Convert.ToDateTime(reader["StartDate"]);

                            item.EndDate =
                                Convert.ToDateTime(reader["EndDate"]);

                            item.MaxUses =
                                reader["MaxUses"] == DBNull.Value
                                ? (int?)null
                                : Convert.ToInt32(reader["MaxUses"]);

                            item.UsedCount =
                                Convert.ToInt32(reader["UsedCount"]);

                            item.IsActive =
                                Convert.ToBoolean(reader["IsActive"]);

                            item.CreatedAt =
                                Convert.ToDateTime(reader["CreatedAt"]);

                            if (string.IsNullOrEmpty(statusFilter) ||
                                statusFilter == "ALL" ||
                                item.Status == statusFilter)
                            {
                                discounts.Add(item);
                            }
                        }
                    }
                }
            }

            return discounts;
        }

        public AdminDiscountViewModel GetDiscountById(int discountId)
        {
            AdminDiscountViewModel item = null;

            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT *
                    FROM Discounts
                    WHERE DiscountID = @DiscountID
                    LIMIT 1";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@DiscountID", discountId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            item = new AdminDiscountViewModel
                            {
                                DiscountID = Convert.ToInt32(
                                    reader["DiscountID"]),

                                DiscountCode = reader["DiscountCode"].ToString(),

                                Description = reader["Description"] == DBNull.Value
                                    ? ""
                                    : reader["Description"].ToString(),

                                DiscountType = reader["DiscountType"].ToString(),

                                DiscountValue = Convert.ToDecimal(
                                    reader["DiscountValue"]),

                                StartDate = Convert.ToDateTime(
                                    reader["StartDate"]),

                                EndDate = Convert.ToDateTime(
                                    reader["EndDate"]),

                                MaxUses = reader["MaxUses"] == DBNull.Value
                                    ? (int?)null
                                    : Convert.ToInt32(reader["MaxUses"]),

                                UsedCount = Convert.ToInt32(
                                    reader["UsedCount"]),

                                IsActive = Convert.ToBoolean(
                                    reader["IsActive"]),

                                CreatedAt = Convert.ToDateTime(
                                    reader["CreatedAt"])
                            };
                        }
                    }
                }
            }

            return item;
        }

        public bool IsDiscountCodeExists(
            string discountCode, int excludeId = 0)
        {
            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    SELECT COUNT(*)
                    FROM Discounts
                    WHERE LOWER(DiscountCode) = LOWER(@Code)
                    AND DiscountID <> @DiscountID";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Code", discountCode.Trim());
                    cmd.Parameters.AddWithValue("@DiscountID", excludeId);

                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public bool CreateDiscount(AdminDiscountFormViewModel model)
        {
            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    INSERT INTO Discounts
                    (
                        DiscountCode,
                        Description,
                        DiscountType,
                        DiscountValue,
                        StartDate,
                        EndDate,
                        MaxUses,
                        UsedCount,
                        IsActive
                    )
                    VALUES
                    (
                        @DiscountCode,
                        @Description,
                        @DiscountType,
                        @DiscountValue,
                        @StartDate,
                        @EndDate,
                        @MaxUses,
                        0,
                        @IsActive
                    )";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    AddDiscountParameters(cmd, model);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public bool UpdateDiscount(AdminDiscountFormViewModel model)
        {
            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    UPDATE Discounts
                    SET
                        DiscountCode = @DiscountCode,
                        Description = @Description,
                        DiscountType = @DiscountType,
                        DiscountValue = @DiscountValue,
                        StartDate = @StartDate,
                        EndDate = @EndDate,
                        MaxUses = @MaxUses,
                        IsActive = @IsActive
                    WHERE DiscountID = @DiscountID
                    AND UsedCount <= IFNULL(MaxUses, UsedCount)";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    AddDiscountParameters(cmd, model);

                    cmd.Parameters.AddWithValue(
                        "@DiscountID", model.DiscountID);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public bool ToggleDiscountStatus(int discountId)
        {
            using (MySqlConnection con =
                DatabaseConnection.GetConnection())
            {
                con.Open();

                string query = @"
                    UPDATE Discounts
                    SET IsActive = IF(IsActive = 1, 0, 1)
                    WHERE DiscountID = @DiscountID
                    AND (
                        IsActive = 0
                        OR MaxUses IS NULL
                        OR UsedCount < MaxUses
                    )";

                using (MySqlCommand cmd =
                    new MySqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@DiscountID", discountId);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        private void AddDiscountParameters(
            MySqlCommand cmd,
            AdminDiscountFormViewModel model)
        {
            cmd.Parameters.AddWithValue(
                "@DiscountCode", model.DiscountCode.Trim().ToUpperInvariant());

            cmd.Parameters.AddWithValue(
                "@Description",
                string.IsNullOrWhiteSpace(model.Description)
                    ? (object)DBNull.Value
                    : model.Description.Trim());

            cmd.Parameters.AddWithValue(
                "@DiscountType", model.DiscountType);

            cmd.Parameters.AddWithValue(
                "@DiscountValue", model.DiscountValue);

            cmd.Parameters.AddWithValue(
                "@StartDate", model.StartDate);

            cmd.Parameters.AddWithValue(
                "@EndDate", model.EndDate);

            cmd.Parameters.AddWithValue(
                "@MaxUses",
                model.MaxUses.HasValue
                    ? (object)model.MaxUses.Value
                    : DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@IsActive", model.IsActive ? 1 : 0);
        }
    }
}
