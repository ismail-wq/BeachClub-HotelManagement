using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
    public IActionResult AccessDenied() => View();
    public IActionResult Error() => View();

    public IActionResult HttpStatus(int code)
    {
        if (code == 404)
            return View("NotFound");
        return View("Error");
    }
}
