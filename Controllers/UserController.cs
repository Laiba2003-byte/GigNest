using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;

public class UserController : Controller
{
    private readonly UserRepository _users;
    private readonly JobRepository _jobs;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserController(UserRepository users, JobRepository jobs, IPasswordHasher<User> passwordHasher)
    {
        _users = users;
        _jobs = jobs;
        _passwordHasher = passwordHasher;
    }

    [AllowAnonymous]
    public IActionResult Register() => View();

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(User user)
    {
        user.email = user.email?.Trim().ToLowerInvariant() ?? string.Empty;
        user.name = user.name?.Trim() ?? string.Empty;
        user.role = user.role?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(user.name) || string.IsNullOrWhiteSpace(user.email) ||
            string.IsNullOrWhiteSpace(user.password) || user.password.Length < 8 ||
            user.role is not ("client" or "freelancer"))
        {
            ViewBag.Error = "Enter a valid name, email, role, and a password of at least 8 characters.";
            return View(user);
        }
        if (_users.GetUserByEmail(user.email) is not null)
        {
            ViewBag.Error = "Email already exists.";
            return View(user);
        }
        user.password = _passwordHasher.HashPassword(user, user.password);
        _users.AddUser(user);
        var insertedUser = _users.GetUserByEmail(user.email)!;
        await SignInAsync(insertedUser);
        return insertedUser.role == "freelancer"
            ? RedirectToAction("CreateFreelancer", "Freelancer")
            : RedirectToAction(nameof(ClientDashboard));
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(); }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        var user = string.IsNullOrWhiteSpace(email) ? null : _users.GetUserByEmail(email.Trim().ToLowerInvariant());
        if (user is null || string.IsNullOrEmpty(password))
        {
            ViewBag.Error = "Invalid email or password.";
            return View();
        }
        var isHash = user.password.StartsWith("AQAAAA", StringComparison.Ordinal);
        var verified = isHash
            ? _passwordHasher.VerifyHashedPassword(user, user.password, password) != PasswordVerificationResult.Failed
            : user.password == password;
        if (!verified)
        {
            ViewBag.Error = "Invalid email or password.";
            return View();
        }
        if (!isHash) _users.UpdatePassword(user.user_id, _passwordHasher.HashPassword(user, password));
        await SignInAsync(user);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        if (user.role == "admin") return RedirectToAction("Index", "Admin");
        return user.role == "freelancer" ? RedirectToAction("FreelancerDashboard", "Freelancer") : RedirectToAction(nameof(ClientDashboard));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [Authorize(Roles = "client")]
    public IActionResult ClientDashboard() => View(_jobs.GetJobsByClientId(CurrentUserId));

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task SignInAsync(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.user_id.ToString()),
            new Claim(ClaimTypes.Name, user.name),
            new Claim(ClaimTypes.Email, user.email),
            new Claim(ClaimTypes.Role, user.role.ToLowerInvariant())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}
