using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Gamefix.Web.Controllers
{
    [AllowAnonymous]
    public class CulturaController : Controller
    {
        private static readonly HashSet<string> SupportedCultures =
        [
            "es-CR",
            "en-US"
        ];

        // Paso 5: guardar la cultura elegida en la cookie que lee RequestLocalization.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cambiar(string culture, string? returnUrl)
        {
            if (!SupportedCultures.Contains(culture))
            {
                return BadRequest();
            }

            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax
                });

            if (!Url.IsLocalUrl(returnUrl))
            {
                return RedirectToAction("Index", "Home");
            }

            return LocalRedirect(returnUrl);
        }
    }
}
