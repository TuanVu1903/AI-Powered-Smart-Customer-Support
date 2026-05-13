using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Models.Base;

namespace WebApp.Controllers;
public abstract class BaseController : Controller
{
    SiteProvider? provider;
    protected SiteProvider Provider => provider ??= new SiteProvider(HttpContext.RequestServices.GetRequiredService<IConfiguration>());
}