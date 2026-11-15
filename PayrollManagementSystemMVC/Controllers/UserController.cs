using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    // Only administrators can manage user accounts.
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserService _userService = new UserService();

        public IActionResult Index()
        {
            ViewBag.CurrentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return View(_userService.GetAll());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(string? username, string? fullName, string? role, string? password)
        {
            string? error = _userService.ValidateNewUser(username, fullName, role, password);
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.Username = username;
                ViewBag.FullName = fullName;
                ViewBag.Role = role;
                return View();
            }

            _userService.CreateUser(username!, fullName!, role!, password!);
            TempData["Success"] = "User '" + username!.Trim() + "' created.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ToggleActive(int id)
        {
            int currentId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = _userService.GetById(id);
            if (user == null) return NotFound();

            if (user.UserId == currentId)
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction("Index");
            }
            if (user.IsActive && user.Role == "Admin" && _userService.CountActiveAdmins() <= 1)
            {
                TempData["Error"] = "At least one active administrator is required.";
                return RedirectToAction("Index");
            }

            _userService.SetActive(id, !user.IsActive);
            TempData["Success"] = "User '" + user.Username + "' is now " + (user.IsActive ? "inactive." : "active.");
            return RedirectToAction("Index");
        }

        public IActionResult ResetPassword(int id)
        {
            var user = _userService.GetById(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        public IActionResult ResetPassword(int id, string? newPassword)
        {
            var user = _userService.GetById(id);
            if (user == null) return NotFound();

            string? error = _userService.ValidatePassword(newPassword);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(user);
            }

            _userService.SetPassword(id, newPassword!);
            TempData["Success"] = "Password for '" + user.Username + "' has been reset.";
            return RedirectToAction("Index");
        }
    }
}
