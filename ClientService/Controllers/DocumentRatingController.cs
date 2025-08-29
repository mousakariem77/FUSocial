using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class DocumentRatingController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}