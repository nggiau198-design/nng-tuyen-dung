using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;

namespace WebApplication1.Services;

// A form opened before the site restarted (or before signing in/out in another tab) carries an
// antiforgery token the server no longer accepts. Instead of a bare "HTTP ERROR 400" page, send the
// user back to the form page (which gets a fresh token) with a message to try again.
public class AntiforgeryFailureFilter : IAlwaysRunResultFilter
{
    private const string MessageKey = "Trang đã hết hạn do web vừa khởi động lại hoặc bạn vừa đăng nhập ở tab khác. Vui lòng thử lại.";
    private readonly ITempDataDictionaryFactory _tempData;
    private readonly IStringLocalizer<SharedResource> _l;

    public AntiforgeryFailureFilter(ITempDataDictionaryFactory tempData, IStringLocalizer<SharedResource> l)
    {
        _tempData = tempData;
        _l = l;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult) return;
        var http = context.HttpContext;
        var req = http.Request;
        // The admin area is Vietnamese-only; the public site follows the chosen language
        var isAdmin = string.Equals(context.RouteData.Values["area"]?.ToString(), "Admin", StringComparison.OrdinalIgnoreCase);
        var message = isAdmin ? MessageKey : _l[MessageKey].Value;

        // Requests sent from JavaScript get JSON they can show
        if (req.Headers.ContainsKey("RequestVerificationToken") || req.Headers["X-Requested-With"] == "fetch")
        {
            context.Result = new BadRequestObjectResult(new { error = message });
            return;
        }

        // Back to the page that held the form, only if it is on this site
        var target = req.Path + req.QueryString;
        if (Uri.TryCreate(req.Headers.Referer.ToString(), UriKind.Absolute, out var referer)
            && string.Equals(referer.Authority, req.Host.Value, StringComparison.OrdinalIgnoreCase))
            target = referer.PathAndQuery;

        // The antiforgery check runs before the filter that normally saves TempData, so save it here
        var tempData = _tempData.GetTempData(http);
        tempData["Error"] = message;
        tempData.Save();
        context.Result = new LocalRedirectResult(target);
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
