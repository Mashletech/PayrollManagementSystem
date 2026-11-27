using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService = new UserService();

        // Optional "demo login" note on the login page. It only appears when the
        // SHOW_DEMO_LOGIN environment variable is "true", and the text comes from
        // environment variables, so no password is stored in the code or on GitHub.
        private void SetDemoNote()
        {
            if (Environment.GetEnvironmentVariable("SHOW_DEMO_LOGIN") == "true")
            {
                ViewBag.DemoUser = Environment.GetEnvironmentVariable("DEMO_LOGIN_USER");
                ViewBag.DemoPassword = Environment.GetEnvironmentVariable("DEMO_LOGIN_PASSWORD");
            }
        }

        [AllowAnonymous]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            SetDemoNote();
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string? username, string? password, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.Username = username;
            SetDemoNote();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter your username and password.";
                return View();
            }

            Models.User? user;
            try
            {
                user = _userService.Authenticate(username, password);
            }
            catch (Exception)
            {
                ViewBag.Error = "Could not reach the database. Please try again.";
                return View();
            }

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("FullName", user.FullName),
                new Claim(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string? currentPassword, string? newPassword, string? confirmPassword)
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = _userService.GetById(userId);

            if (user == null || string.IsNullOrEmpty(currentPassword) || !PasswordHasher.Verify(currentPassword, user.PasswordHash))
            {
                ViewBag.Error = "Your current password is incorrect.";
                return View();
            }
            string? error = _userService.ValidatePassword(newPassword);
            if (error == null && newPassword != confirmPassword) error = "The new passwords do not match.";
            if (error != null)
            {
                ViewBag.Error = error;
                return View();
            }

            _userService.SetPassword(userId, newPassword!);
            TempData["Success"] = "Your password has been changed.";
            return RedirectToAction("Index", "Home");
        }
    }
}
