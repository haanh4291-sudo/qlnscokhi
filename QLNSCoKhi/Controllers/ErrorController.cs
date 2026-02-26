using Microsoft.AspNetCore.Mvc;

namespace QLNSCoKhi.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/403")]
        public IActionResult AccessDenied403()
        {
            Response.StatusCode = 403;
            return View("AccessDenied403");
        }
    }
}
