namespace DemoMVC.Controllers;

internal static class AjaxRequestExtensions
{
    public static bool IsAjaxRequest(this HttpRequest request) =>
        string.Equals(
            request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);
}
