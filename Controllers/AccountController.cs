using Microsoft.AspNetCore.Mvc;

namespace ReportsApp.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            if ((username == "teamcctns" && password == "@Cctns1234") ||
                 (username == "nodalofficer" && password == "nodalofficer@01") ||
                (username == "cctnssupport1" && password == "cctns@01") ||
                (username == "cctnssupport2" && password == "cctns@02"))

            {
                HttpContext.Session.SetString("Username", username);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Invalid username or password";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }

}
