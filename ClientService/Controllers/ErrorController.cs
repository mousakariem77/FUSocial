using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class ErrorController : Controller
{
    public IActionResult Authorize()
    {
        return View();
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    public IActionResult NotFound()
    {
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }

    public IActionResult Locked()
    {
        return View();
    }
}