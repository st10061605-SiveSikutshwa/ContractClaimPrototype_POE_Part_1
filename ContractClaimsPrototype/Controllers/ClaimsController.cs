using Microsoft.AspNetCore.Mvc;
using ContractClaimsPrototype.Models;
using ContractClaimsPrototype.Services;


namespace ContractClaimsPrototype.Controllers
{
    public class ClaimsController : Controller
    {
        private readonly FakeDataService _data;
        public ClaimsController(FakeDataService data) => _data = data;


        // Track list for any role
        public IActionResult Track() => View(_data.ListClaims());


        // Details timeline
        public IActionResult Details(int id)
        {
            var model = _data.GetDetails(id);
            return model is null ? NotFound() : View(model);
        }


        // Lecturer: submit claim
        [HttpGet]
        public IActionResult Submit() => View(new SubmitClaimVM());


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Submit(SubmitClaimVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);
            var added = _data.Add(vm);
            TempData["toast"] = $"Claim {added.Id} submitted";
            return RedirectToAction(nameof(Details), new { id = added.Id });
        }


        // Lecturer: upload supporting docs (prototype: no real files)
        [HttpGet]
        public IActionResult Upload(int id)
        {
            var model = _data.GetDetails(id);
            return model is null ? NotFound() : View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Upload(int id, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                ModelState.AddModelError("fileName", "Please type a file name (prototype)");
                return View(_data.GetDetails(id));
            }
            _data.AddDocument(id, fileName);
            TempData["toast"] = $"'{fileName}' added";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
