
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StarEvents.Database;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class AdminLoyaltyService
    {
        // ==========================================
        // GET CUSTOMER LOYALTY INFORMATION
        // ==========================================

        public AdminLoyaltyViewModel GetCustomers(string searchTerm = "")
        {
            AdminLoyaltyViewModel model = new AdminLoyaltyViewModel();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string summarySql = @"
                    SELECT
                        COUNT(*) AS TotalCustomers,
                        COALESCE(SUM(Balance), 0) AS TotalBalance,
                        COALESCE(SUM(Earned), 0) AS TotalEarned,
                        COALESCE(SUM(Redeemed), 0) AS TotalRedeemed
                    FROM
                    (
                        SELECT
                            c.CustomerID,
                            COALESCE(SUM(
                                CASE
                                    WHEN lp.TransactionType = 'EARN'
                                        THEN lp.Points
                                    WHEN lp.TransactionType = 'REDEEM'
                                        THEN -lp.Points
                                    WHEN lp.TransactionType = 'ADJUST'
                                        THEN lp.Points
                                    ELSE 0
                                END
                            ), 0) AS Balance,

                            COALESCE(SUM(
                                CASE
                                    WHEN lp.TransactionType = 'EARN'
                                        THEN lp.Points
                                    ELSE 0
                                END
                            ), 0) AS Earned,

                            COALESCE(SUM(
                                CASE
                                    WHEN lp.TransactionType = 'REDEEM'
                                        THEN lp.Points
                                    ELSE 0
                                END
                            ), 0) AS Redeemed

                        FROM Customers c
                        LEFT JOIN loyaltypoints lp
                            ON c.CustomerID = lp.CustomerID
                        GROUP BY c.CustomerID
                    ) AS CustomerBalances";

                using (MySqlCommand cmd = new MySqlCommand(summarySql, con))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        model.TotalCustomers =
                            Convert.ToInt32(reader["TotalCustomers"]);

                        model.TotalPointsBalance =
                            Convert.ToInt32(reader["TotalBalance"]);

                        model.TotalPointsIssued =
                            Convert.ToInt32(reader["TotalEarned"]);

                        model.TotalPointsRedeemed =
                            Convert.ToInt32(reader["TotalRedeemed"]);
                    }
                }

                string sql = @"
                    SELECT
                        c.CustomerID,
                        u.UserID,
                        u.FullName,
                        u.Email,

                        COALESCE(SUM(
                            CASE
                                WHEN lp.TransactionType = 'EARN'
                                    THEN lp.Points
                                WHEN lp.TransactionType = 'REDEEM'
                                    THEN -lp.Points
                                WHEN lp.TransactionType = 'ADJUST'
                                    THEN lp.Points
                                ELSE 0
                            END
                        ), 0) AS PointsBalance,

                        COALESCE(SUM(
                            CASE
                                WHEN lp.TransactionType = 'EARN'
                                    THEN lp.Points
                                ELSE 0
                            END
                        ), 0) AS TotalEarned,

                        COALESCE(SUM(
                            CASE
                                WHEN lp.TransactionType = 'REDEEM'
                                    THEN lp.Points
                                ELSE 0
                            END
                        ), 0) AS TotalRedeemed

                    FROM Customers c
                    INNER JOIN Users u
                        ON c.UserID = u.UserID

                    LEFT JOIN loyaltypoints lp
                        ON c.CustomerID = lp.CustomerID

                    WHERE
                        (@SearchTerm = ''
                         OR u.FullName LIKE @SearchPattern
                         OR u.Email LIKE @SearchPattern
                         OR CAST(c.CustomerID AS CHAR) = @SearchTerm)

                    GROUP BY
                        c.CustomerID,
                        u.UserID,
                        u.FullName,
                        u.Email

                    ORDER BY u.FullName ASC";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    string search = (searchTerm ?? "").Trim();

                    cmd.Parameters.AddWithValue("@SearchTerm", search);
                    cmd.Parameters.AddWithValue(
                        "@SearchPattern", "%" + search + "%");

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Customers.Add(
                                new AdminLoyaltyCustomerViewModel
                                {
                                    CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                    UserID = Convert.ToInt32(reader["UserID"]),
                                    FullName = reader["FullName"].ToString(),
                                    Email = reader["Email"].ToString(),
                                    PointsBalance = Convert.ToInt32(reader["PointsBalance"]),
                                    TotalEarned = Convert.ToInt32(reader["TotalEarned"]),
                                    TotalRedeemed = Convert.ToInt32(reader["TotalRedeemed"])
                                });
                        }
                    }
                }
            }

            model.SearchTerm = searchTerm;

            return model;
        }

        // ==========================================
        // GET ONE CUSTOMER
        // ==========================================

        public AdminLoyaltyCustomerViewModel GetCustomer(int customerId)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        c.CustomerID,
                        u.UserID,
                        u.FullName,
                        u.Email,

                        COALESCE(SUM(
                            CASE
                                WHEN lp.TransactionType = 'EARN'
                                    THEN lp.Points
                                WHEN lp.TransactionType = 'REDEEM'
                                    THEN -lp.Points
                                WHEN lp.TransactionType = 'ADJUST'
                                    THEN lp.Points
                                ELSE 0
                            END
                        ), 0) AS PointsBalance

                    FROM Customers c

                    INNER JOIN Users u
                        ON c.UserID = u.UserID

                    LEFT JOIN loyaltypoints lp
                        ON c.CustomerID = lp.CustomerID

                    WHERE c.CustomerID = @CustomerID

                    GROUP BY c.CustomerID, u.UserID, u.FullName, u.Email";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        return new AdminLoyaltyCustomerViewModel
                        {
                            CustomerID = Convert.ToInt32(reader["CustomerID"]),
                            UserID = Convert.ToInt32(reader["UserID"]),
                            FullName = reader["FullName"].ToString(),
                            Email = reader["Email"].ToString(),
                            PointsBalance = Convert.ToInt32(reader["PointsBalance"])
                        };
                    }
                }
            }
        }

        // ==========================================
        // MANUALLY ADJUST CUSTOMER POINTS
        // ==========================================

        public bool AdjustPoints(
            int customerId,
            int points,
            string adjustmentType,
            string description)
        {
            if (points <= 0)
                return false;

            if (adjustmentType != "ADD" &&
                adjustmentType != "DEDUCT")
                return false;

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                using (MySqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        string customerSql = @"
                            SELECT CustomerID
                            FROM Customers
                            WHERE CustomerID = @CustomerID
                            FOR UPDATE";

                        using (MySqlCommand cmd = new MySqlCommand(
                            customerSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@CustomerID", customerId);

                            if (cmd.ExecuteScalar() == null)
                            {
                                transaction.Rollback();
                                return false;
                            }
                        }

                        string balanceSql = @"
                            SELECT COALESCE(SUM(
                                CASE
                                    WHEN TransactionType = 'EARN'
                                        THEN Points
                                    WHEN TransactionType = 'REDEEM'
                                        THEN -Points
                                    WHEN TransactionType = 'ADJUST'
                                        THEN Points
                                    ELSE 0
                                END
                            ), 0)
                            FROM loyaltypoints
                            WHERE CustomerID = @CustomerID";

                        int balance;

                        using (MySqlCommand cmd = new MySqlCommand(
                            balanceSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@CustomerID", customerId);

                            balance = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        int adjustmentPoints =
                            adjustmentType == "ADD" ? points : -points;

                        if (adjustmentType == "DEDUCT" &&
                            balance < points)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        string insertSql = @"
                            INSERT INTO loyaltypoints
                            (
                                CustomerID,
                                BookingID,
                                Points,
                                TransactionType,
                                Description
                            )
                            VALUES
                            (
                                @CustomerID,
                                NULL,
                                @Points,
                                'ADJUST',
                                @Description
                            )";

                        using (MySqlCommand cmd = new MySqlCommand(
                            insertSql, con, transaction))
                        {
                            cmd.Parameters.AddWithValue(
                                "@CustomerID", customerId);

                            cmd.Parameters.AddWithValue(
                                "@Points", adjustmentPoints);

                            cmd.Parameters.AddWithValue(
                                "@Description",
                                string.IsNullOrWhiteSpace(description)
                                    ? "Admin loyalty points adjustment"
                                    : description.Trim());

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // ==========================================
        // GET LOYALTY TRANSACTIONS
        // ==========================================

        public LoyaltyTransactionViewModel GetTransactions(
            string searchTerm = "",
            string transactionType = "",
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            LoyaltyTransactionViewModel model =
                new LoyaltyTransactionViewModel();

            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT
                        lp.LoyaltyID,
                        lp.CustomerID,
                        u.FullName,
                        u.Email,
                        lp.BookingID,
                        lp.Points,
                        lp.TransactionType,
                        lp.Description,
                        lp.CreatedAt

                    FROM loyaltypoints lp

                    INNER JOIN Customers c
                        ON lp.CustomerID = c.CustomerID

                    INNER JOIN Users u
                        ON c.UserID = u.UserID

                    WHERE
                        (@SearchTerm = ''
                         OR u.FullName LIKE @SearchPattern
                         OR u.Email LIKE @SearchPattern
                         OR CAST(lp.CustomerID AS CHAR) = @SearchTerm)

                        AND (@TransactionType = ''
                             OR lp.TransactionType = @TransactionType)

                        AND (@StartDate IS NULL
                             OR lp.CreatedAt >= @StartDate)

                        AND (@EndDate IS NULL
                             OR lp.CreatedAt < @EndDate)

                    ORDER BY lp.CreatedAt DESC, lp.LoyaltyID DESC";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    string search = (searchTerm ?? "").Trim();

                    cmd.Parameters.AddWithValue("@SearchTerm", search);
                    cmd.Parameters.AddWithValue(
                        "@SearchPattern", "%" + search + "%");

                    cmd.Parameters.AddWithValue(
                        "@TransactionType",
                        transactionType ?? "");

                    cmd.Parameters.AddWithValue(
                        "@StartDate",
                        startDate.HasValue
                            ? (object)startDate.Value.Date
                            : DBNull.Value);

                    cmd.Parameters.AddWithValue(
                        "@EndDate",
                        endDate.HasValue
                            ? (object)endDate.Value.Date.AddDays(1)
                            : DBNull.Value);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Transactions.Add(
                                new LoyaltyTransactionItemViewModel
                                {
                                    LoyaltyID = Convert.ToInt32(reader["LoyaltyID"]),
                                    CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                    CustomerName = reader["FullName"].ToString(),
                                    Email = reader["Email"].ToString(),

                                    BookingID = reader["BookingID"] == DBNull.Value
                                        ? (int?)null
                                        : Convert.ToInt32(reader["BookingID"]),

                                    Points = Convert.ToInt32(reader["Points"]),
                                    TransactionType = reader["TransactionType"].ToString(),

                                    Description = reader["Description"] == DBNull.Value
                                        ? ""
                                        : reader["Description"].ToString(),

                                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
                                });
                        }
                    }
                }
            }

            model.SearchTerm = searchTerm;
            model.TransactionType = transactionType;
            model.StartDate = startDate;
            model.EndDate = endDate;
            model.TotalTransactions = model.Transactions.Count;

            return model;
        }

        // ==========================================
        // GET LOYALTY SETTINGS
        // ==========================================

        public LoyaltySettingsViewModel GetSettings()
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    SELECT *
                    FROM loyaltysettings
                    ORDER BY SettingID ASC
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new LoyaltySettingsViewModel
                        {
                            SettingID = Convert.ToInt32(reader["SettingID"]),
                            PointsPerAmount = Convert.ToInt32(reader["PointsPerAmount"]),
                            AmountPerPoint = Convert.ToDecimal(reader["AmountPerPoint"]),
                            MinimumRedeemPoints = Convert.ToInt32(reader["MinimumRedeemPoints"]),
                            MaxRedemptionPercentage = Convert.ToDecimal(reader["MaxRedemptionPercentage"])
                        };
                    }
                }
            }

            return null;
        }

        // ==========================================
        // UPDATE LOYALTY SETTINGS
        // ==========================================

        public bool UpdateSettings(LoyaltySettingsViewModel model)
        {
            using (MySqlConnection con = DatabaseConnection.GetConnection())
            {
                con.Open();

                string sql = @"
                    UPDATE loyaltysettings
                    SET
                        PointsPerAmount = @PointsPerAmount,
                        AmountPerPoint = @AmountPerPoint,
                        MinimumRedeemPoints = @MinimumRedeemPoints,
                        MaxRedemptionPercentage = @MaxRedemptionPercentage
                    WHERE SettingID = @SettingID";

                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue(
                        "@PointsPerAmount", model.PointsPerAmount);

                    cmd.Parameters.AddWithValue(
                        "@AmountPerPoint", model.AmountPerPoint);

                    cmd.Parameters.AddWithValue(
                        "@MinimumRedeemPoints", model.MinimumRedeemPoints);

                    cmd.Parameters.AddWithValue(
                        "@MaxRedemptionPercentage",
                        model.MaxRedemptionPercentage);

                    cmd.Parameters.AddWithValue(
                        "@SettingID", model.SettingID);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}
