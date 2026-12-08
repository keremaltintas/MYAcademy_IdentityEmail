using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class ErrorPagesController : Controller
    {
        public IActionResult Page401()
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return View();
        }
        public IActionResult Page403()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
        public IActionResult Page404()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View();
        }
        public IActionResult  Page500()
        {
            Response.StatusCode = 500;
            return View();
        }
    }
}
