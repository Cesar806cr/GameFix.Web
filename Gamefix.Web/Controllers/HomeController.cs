using System.Diagnostics;
using Gamefix.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace Gamefix.Web.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index() => View();

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpGet]
        public IActionResult ErrorHandler(string? messagesJson)
        {
            var messages = string.IsNullOrWhiteSpace(messagesJson)
                ? new List<string> { "Ocurrió un error inesperado." }
                : JsonConvert.DeserializeObject<ErrorMiddlewareViewModel>(messagesJson)
                    ?.ListMessages ?? new List<string> { "Ocurrió un error inesperado." };

            return View(messages);
        }
    }
}
