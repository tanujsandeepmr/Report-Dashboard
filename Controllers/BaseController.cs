using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;

namespace ReportsApp.Controllers
{
    // 🔐 Custom session authorization attribute
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class SessionAuthorizeAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var user = context.HttpContext.Session.GetString("Username");

            if (string.IsNullOrEmpty(user))
            {
                context.Result = new RedirectToActionResult(
                    "Login",
                    "Account",
                    null
                );
            }
        }
    }

    // 🔒 Base controller that applies authentication
    [SessionAuthorize]
    public class BaseController : Controller
    {
    }
}
