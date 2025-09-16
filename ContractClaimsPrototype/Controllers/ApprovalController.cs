using Microsoft.AspNetCore.Mvc;
using ContractClaimsPrototype.Models;
using ContractClaimsPrototype.Services;


namespace ContractClaimsPrototype.Controllers
{
    public class ApprovalsController : Controller
    {
        private readonly FakeDataService _data;
        public ApprovalsController(FakeDataService data) => _data = data;


        // Coordinator / Manager work queue
        public IActionResult Index() => View(_data.ListClaims());


        // Quick transitions to simulate verify/approve/settle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Move(int id, ClaimStatus to)
        {
            _data.Transition(id, to);
            TempData["toast"] = $"Claim {id} → {to}";
            return RedirectToAction(nameof(Index));
        }
    }
}