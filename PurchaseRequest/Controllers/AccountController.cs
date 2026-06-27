using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using PurchaseRequest.Data;
using PurchaseRequest.Models;
using PurchaseRequest.Services;
using PurchaseRequest.ViewModels;

namespace PurchaseRequest.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly AuditService _audit;
    private readonly ILogger<AccountController> _logger;

    public AccountController(AppDbContext context, IConfiguration configuration, AuditService audit, ILogger<AccountController> logger)
    {
        _context = context;
        _configuration = configuration;
        _audit = audit;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (HttpContext.Session.GetString("UserId") != null)
            return RedirectToAction("Index", "Dashboard");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var connString = _configuration.GetConnectionString("DefaultConnection")!;
            using var conn = new NpgsqlConnection(connString);
            await conn.OpenAsync();

            using var cmd = new NpgsqlCommand(
                @"SELECT u.id, u.username, u.email, u.password_hash, u.full_name, 
                         d.dept_name, u.role::text, u.is_active
                  FROM users u
                  JOIN departments d ON d.id = u.department
                  WHERE u.username = @u OR u.email = @u", conn);
            cmd.Parameters.AddWithValue("u", model.Username);

            using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                _logger.LogWarning("User not found: {Username}", model.Username);
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            var userId = reader.GetInt64(0);
            var username = reader.GetString(1);
            var email = reader.GetString(2);
            var passwordHash = reader.GetString(3);
            var fullName = reader.GetString(4);
            var deptName = reader.GetString(5);
            var roleStr = reader.GetString(6);
            var isActive = reader.GetBoolean(7);

            await reader.CloseAsync();

            if (!isActive)
            {
                _logger.LogWarning("Inactive user attempted login: {Username}", username);
                ModelState.AddModelError("", "Account is disabled.");
                return View(model);
            }

            var md5Hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(model.Password))).ToLowerInvariant();

            if (md5Hash != passwordHash.ToLowerInvariant())
            {
                _logger.LogWarning("Invalid password for user: {Username}", username);
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            Enum.TryParse<UserRole>(roleStr, out var role);

            HttpContext.Session.SetString("UserId", userId.ToString());
            HttpContext.Session.SetString("Username", username);
            HttpContext.Session.SetString("Email", email);
            HttpContext.Session.SetString("FullName", fullName);
            HttpContext.Session.SetString("Department", deptName);
            HttpContext.Session.SetString("Role", role.ToString());

            _logger.LogInformation("User logged in: {Username}, Role: {Role}", username, role);

            using var updateCmd = new NpgsqlCommand(
                "UPDATE users SET last_login_at = NOW(), updated_at = NOW() WHERE id = @id", conn);
            updateCmd.Parameters.AddWithValue("id", userId);
            await updateCmd.ExecuteNonQueryAsync();

            await _audit.LogAsync("LOGIN", "User", userId, username, userId);

            return RedirectToAction("Index", "Dashboard");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login error for: {Username}", model.Username);
            ModelState.AddModelError("", "An error occurred during login. Please try again.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        var username = HttpContext.Session.GetString("Username");
        var userId = HttpContext.Session.GetString("UserId");

        if (!string.IsNullOrEmpty(userId))
            await _audit.LogAsync("LOGOUT", "User", long.Parse(userId), username, long.Parse(userId));

        HttpContext.Session.Clear();
        _logger.LogInformation("User logged out: {Username}", username);
        return RedirectToAction("Login");
    }
}
