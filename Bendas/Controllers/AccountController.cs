using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Bendas.Controllers
{
	public class AccountController : Controller
	{
		[AllowAnonymous]
		public IActionResult Login()
		{
			return View();
		}

		[HttpPost]
		[AllowAnonymous]
		public async Task<IActionResult> Login(string username, string password)
		{
			// DEMO login
			//TODO store to DB...
			if (username == "demo" && password == "demo")
			{
				var claims = new List<Claim>
				{
					new Claim(ClaimTypes.Name, username)
				};

				var identity = new ClaimsIdentity(
					claims, CookieAuthenticationDefaults.AuthenticationScheme);

				await HttpContext.SignInAsync(
					CookieAuthenticationDefaults.AuthenticationScheme,
					new ClaimsPrincipal(identity));

				return RedirectToAction("Index", "Tournament");
			}

			ViewBag.Error = "Invalid login";
			return View();
		}

		public async Task<IActionResult> Logout()
		{
			await HttpContext.SignOutAsync();
			return RedirectToAction("Login");
		}
	}
}
