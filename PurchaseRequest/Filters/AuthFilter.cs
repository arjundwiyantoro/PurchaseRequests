using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PurchaseRequest.Filters;

public class AuthFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var controller = context.Controller as Controller;
        if (controller == null) return;

        var isAccountController = controller.ControllerContext.ActionDescriptor.ControllerName == "Account";
        if (isAccountController) return;

        var session = context.HttpContext.Session;
        var userId = session.GetString("UserId");

        if (string.IsNullOrEmpty(userId))
        {
            context.Result = new RedirectToActionResult("Login", "Account", null);
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
