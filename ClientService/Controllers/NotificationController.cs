using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class NotificationController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}