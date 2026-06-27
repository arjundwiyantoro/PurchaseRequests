using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using PurchaseRequest.Filters;

namespace PurchaseRequest.Tests.Filters;

public class DummyController : Controller { }

public class AuthFilterTests
{
    private void Setup(out ActionExecutingContext context, string? userId, string controllerName)
    {
        var httpContext = new DefaultHttpContext();
        var sessionMock = new Mock<ISession>();

        if (userId != null)
        {
            var bytes = Encoding.UTF8.GetBytes(userId);
            sessionMock.Setup(s => s.TryGetValue("UserId", out bytes)).Returns(true);
        }
        else
        {
            byte[]? b = null;
            sessionMock.Setup(s => s.TryGetValue("UserId", out b)).Returns(false);
        }

        httpContext.Session = sessionMock.Object;

        var actionDescriptor = new ControllerActionDescriptor { ControllerName = controllerName };
        var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);

        var dummyController = new DummyController
        {
            ControllerContext = new ControllerContext(actionContext)
        };

        context = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>()!,
            dummyController);
    }

    [Fact]
    public void NoSession_RedirectsToLogin()
    {
        Setup(out var context, null, "Dashboard");
        var filter = new AuthFilter();

        filter.OnActionExecuting(context);

        Assert.IsType<RedirectToActionResult>(context.Result);
        var redirect = (RedirectToActionResult)context.Result!;
        Assert.Equal("Login", redirect.ActionName);
        Assert.Equal("Account", redirect.ControllerName);
    }

    [Fact]
    public void WithSession_DoesNotRedirect()
    {
        Setup(out var context, "1", "Dashboard");
        var filter = new AuthFilter();

        filter.OnActionExecuting(context);

        Assert.Null(context.Result);
    }

    [Fact]
    public void AccountController_AllowedWithoutSession()
    {
        Setup(out var context, null, "Account");
        var filter = new AuthFilter();

        filter.OnActionExecuting(context);

        Assert.Null(context.Result);
    }
}
