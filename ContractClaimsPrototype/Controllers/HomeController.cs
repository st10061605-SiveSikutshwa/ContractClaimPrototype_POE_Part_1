using Microsoft.AspNetCore.Mvc;

namespace ContractClaimsPrototype.Controllers
{
    public class HomeController : Controller
    {
        // GET /
        public IActionResult Index() => View();
    }
}
