using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace WebApplication1.Areas.Admin.Controllers;

// Pages any signed-in account can use (staff included). Every POST must carry the antiforgery token.
[Area("Admin")]
[Authorize]
[AutoValidateAntiforgeryToken]
public abstract class PortalControllerBase : Controller
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected bool IsAdmin => User.IsInRole(Roles.Admin);

    protected void Flash(string message) => TempData["Success"] = message;
    protected void FlashError(string message) => TempData["Error"] = message;
}

// Administrator-only pages
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : PortalControllerBase
{
}
