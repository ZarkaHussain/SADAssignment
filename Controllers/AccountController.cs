
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SADAssignment.Models;

namespace SADAssignment.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Email and password are required.");

                return View();
            }

            var result = await _signInManager.PasswordSignInAsync(
                email,
                password,
                isPersistent: false,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // Return to the originally requested page if it is local.
                if (Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                // Retrieve the authenticated user's account.
                var user = await _userManager.FindByNameAsync(email);

                if (user != null)
                {
                    // UC004 and UC005 - Tutor attendance management.
                    if (await _userManager.IsInRoleAsync(user, "Tutor"))
                    {
                        return RedirectToAction(
                            "Index", "TutorAttendance");
                    }

                    // UC002 and UC003 - Student attendance.
                    if (await _userManager.IsInRoleAsync(user, "Student"))
                    {
                        return RedirectToAction(
                            "Index", "StudentAttendance");
                    }
                }

                // Default destination for Admin and other roles.
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }
    }
}
