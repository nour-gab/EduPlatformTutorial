using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.Controllers
{
    // Stub error controller. Program.cs uses:
    //   app.UseExceptionHandler("/Home/Error");
    //   app.UseStatusCodePagesWithReExecute("/error/{0}");
    // See Ch.15 §15.7.
    public class ErrorController : Controller
    {
        // [Route] (not [HttpGet]): re-executed requests keep their original verb, e.g. a failed POST.
        [Route("/Home/Error")]
        public IActionResult Index() => View("Error");

        [Route("/error/{code}")]
        public IActionResult Status(int code) => code switch
        {
            404 => View("404"),
            403 => View("403"),
            _ => View("Error"),
        };
    }
}
