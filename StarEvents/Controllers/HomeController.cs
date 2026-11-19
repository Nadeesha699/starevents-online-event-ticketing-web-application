using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using MySql.Data.MySqlClient;
using StarEvents.Database;

namespace StarEvents.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {


            return View();

        }

    }
}