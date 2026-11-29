using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize]
public class EpcController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
