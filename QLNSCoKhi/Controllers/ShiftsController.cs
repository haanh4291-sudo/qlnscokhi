using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QLNSCoKhi.Controllers
{
    [Authorize]
    public class ShiftsController : Controller
    {
        [Authorize(Roles = "Admin,HR,CB,QD")]
        public IActionResult Index() => View();
    }
}
