using System.Diagnostics;
using AmandlaLockerSystem.Models;
using Microsoft.AspNetCore.Mvc;


namespace AmandlaLockerSystem.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        // Check if user is already logged in
        var userType = HttpContext.Session.GetString("UserType");

        return userType switch
        {
            "admin" => RedirectToAction("AdminDashboard", "Admin"),
            "parent" => RedirectToAction("ParentDashboard", "Parent"),
            _ => View(),
        };
    }

    public IActionResult Login()
    {
        // If already logged in, redirect to appropriate dashboard
        var userType = HttpContext.Session.GetString("UserType");

        return userType switch
        {
            "admin" => RedirectToAction("AdminDashboard", "Admin"),
            "parent" => RedirectToAction("ParentDashboard", "Parent"),
            _ => View(),
        };
    }

    public IActionResult Register()
    {
        // If already logged in, redirect to appropriate dashboard
        var userType = HttpContext.Session.GetString("UserType");

        return userType switch
        {
            "admin" => RedirectToAction("AdminDashboard", "Admin"),
            "parent" => RedirectToAction("ParentDashboard", "Parent"),
            _ => View(),
        };
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
