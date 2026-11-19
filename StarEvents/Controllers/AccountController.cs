
using System;
using System.Web.Mvc;
using MySql.Data.MySqlClient;
using StarEvents.Models;
using StarEvents.Services;
using StarEvents.Database;

namespace StarEvents.Controllers
{
    public class AccountController : Controller
    {
        private readonly AccountService accountService =
            new AccountService();

        // GET: Account/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(
            User user,
            Customer customer,
            Organizer organizer,
            string confirmPassword)
        {
            if (user == null)
                user = new User();

            if (customer == null)
                customer = new Customer();

            if (organizer == null)
                organizer = new Organizer();

            // Validate common information
            if (string.IsNullOrWhiteSpace(user.FullName) ||
                string.IsNullOrWhiteSpace(user.Email) ||
                string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                ViewBag.Error = "Please fill in all required fields.";
                return View();
            }

            user.FullName = user.FullName.Trim();
            user.Email = user.Email.Trim().ToLowerInvariant();

            // Validate role
            if (user.Role != "CUSTOMER" &&
                user.Role != "ORGANIZER")
            {
                ViewBag.Error = "Please select a valid account type.";
                return View();
            }

            // Validate password
            if (user.PasswordHash.Length < 8)
            {
                ViewBag.Error =
                    "Password must contain at least 8 characters.";

                return View();
            }

            if (user.PasswordHash != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            // Validate selected account type
            if (user.Role == "CUSTOMER")
            {
                if (string.IsNullOrWhiteSpace(customer.Phone))
                {
                    ViewBag.Error = "Phone number is required.";
                    return View();
                }

                customer.Phone = customer.Phone.Trim();
            }

            if (user.Role == "ORGANIZER")
            {
                if (string.IsNullOrWhiteSpace(organizer.BusinessName) ||
                    string.IsNullOrWhiteSpace(organizer.ContactNumber))
                {
                    ViewBag.Error =
                        "Business name and contact number are required.";

                    return View();
                }

                organizer.BusinessName =
                    organizer.BusinessName.Trim();

                organizer.ContactNumber =
                    organizer.ContactNumber.Trim();
            }

            try
            {
                // Check duplicate email
                using (var con = DatabaseConnection.GetConnection())
                {
                    con.Open();

                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Users
                        WHERE Email = @Email";

                    using (var cmd = new MySqlCommand(checkQuery, con))
                    {
                        cmd.Parameters.AddWithValue(
                            "@Email", user.Email);

                        int count = Convert.ToInt32(
                            cmd.ExecuteScalar());

                        if (count > 0)
                        {
                            ViewBag.Error =
                                "Email already registered.";

                            return View();
                        }
                    }
                }

                bool registered = false;

                // Register Customer
                if (user.Role == "CUSTOMER")
                {
                    registered =
                        accountService.RegisterCustomer(user, customer);
                }

                // Register Organizers
                else if (user.Role == "ORGANIZER")
                {
                    registered =
                        accountService.RegisterOrganizer(user, organizer);
                }

                if (registered)
                {
                    TempData["Success"] =
                        "Registration successful! Please log in.";

                    return RedirectToAction("Login");
                }

                ViewBag.Error =
                    "Registration was unsuccessful. Please try again.";

                return View();
            }
            catch (Exception)
            {
                ViewBag.Error =
                    "Registration failed. Please check your details and try again.";

                return View();
            }
        }

        // GET: Account/Login
        public ActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error =
                    "Please enter your email and password.";

                return View();
            }

            email = email.Trim().ToLowerInvariant();

            try
            {
                using (var con = DatabaseConnection.GetConnection())
                {
                    con.Open();

                    string query = @"
                        SELECT UserID, FullName, Email,
                               PasswordHash, Role, IsActive
                        FROM Users
                        WHERE Email = @Email
                        LIMIT 1";

                    using (var cmd = new MySqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                ViewBag.Error =
                                    "Invalid email or password.";

                                return View();
                            }

                            string storedPassword =
                                reader["PasswordHash"].ToString();

                            string role =
                                reader["Role"].ToString();

                            bool isActive =
                                Convert.ToInt32(reader["IsActive"]) == 1;

                            if (!isActive ||
                                !PasswordHelper.VerifyPassword(
                                    password, storedPassword))
                            {
                                ViewBag.Error =
                                    "Invalid email or password.";

                                return View();
                            }

                            // Validate role
                            if (role != "ADMIN" &&
                                role != "ORGANIZER" &&
                                role != "CUSTOMER")
                            {
                                ViewBag.Error =
                                    "Invalid account role.";

                                return View();
                            }

                            // Store session information
                            Session.Clear();

                            Session["UserID"] =
                                Convert.ToInt32(reader["UserID"]);

                            Session["FullName"] =
                                reader["FullName"].ToString();

                            Session["Email"] =
                                reader["Email"].ToString();

                            Session["Role"] = role;

                            // Role-based redirection
                            if (role == "ADMIN")
                                return RedirectToAction(
                                    "Index", "Admin");

                            if (role == "ORGANIZER")
                                return RedirectToAction(
                                    "Index", "Organizer");

                            return RedirectToAction(
                                "Index", "Customer");
                        }
                    }
                }
            }
            catch (Exception)
            {
                ViewBag.Error =
                    "Unable to log in. Please try again.";

                return View();
            }
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();

            return RedirectToAction("Login");
        }
    }
}
