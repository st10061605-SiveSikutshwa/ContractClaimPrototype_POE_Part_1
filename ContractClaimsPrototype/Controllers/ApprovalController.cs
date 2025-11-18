// Controllers/ApprovalsController.cs
using System.Linq;
using System.Threading.Tasks;
using ContractClaimsPrototype.Data;
using ContractClaimsPrototype.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContractClaimsPrototype.Controllers
{
    public class ApprovalsController : Controller
    {
        private readonly CmcsDbContext _db;
        public ApprovalsController(CmcsDbContext db) => _db = db;

        // GET /Approvals
        // Work queue = anything that still needs attention
        public async Task<IActionResult> Index()
        {
            var items = await _db.Claims
                .Include(c => c.Lecturer)
                .Where(c =>
                       c.Status == ClaimStatus.Submitted
                    || c.Status == ClaimStatus.UnderReview
                    || c.Status == ClaimStatus.Verified)
                .OrderByDescending(c => c.SubmittedAt)
                .Select(c => new ClaimListItemVM
                {
                    Id = c.Id,
                    LecturerName = c.Lecturer != null
                        ? c.Lecturer.FullName
                        : "(no lecturer)",
                    Programme = c.Programme,
                    Month = ToPrettyMonth(c.Month),
                    Amount = c.Amount,
                    Status = c.Status,
                    LastUpdated = c.ApprovedAt ?? c.SubmittedAt
                })
                .AsNoTracking()
                .ToListAsync();

            return View(items); // Views/Approvals/Index.cshtml
        }

        // POST /Approvals/Move
        // Move a claim to a target status from the queue
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(int id, ClaimStatus to, string? notes)
        {
            var claim = await _db.Claims.FindAsync(id);
            if (claim is null) return NotFound();

            // record actor + time whenever we move forward/back
            claim.ApprovedBy = User?.Identity?.Name ?? "Coordinator";
            claim.ApprovedAt = System.DateTime.UtcNow;

            // If UI says "Reject/Return", map to your enum
            // (caller can also pass ReturnedForCorrection directly)
            if (to == ClaimStatus.Submitted) claim.Status = ClaimStatus.Submitted;
            else if (to == ClaimStatus.UnderReview) claim.Status = ClaimStatus.UnderReview;
            else if (to == ClaimStatus.Verified) claim.Status = ClaimStatus.Verified;
            else if (to == ClaimStatus.Approved) claim.Status = ClaimStatus.Approved;
            else if (to == ClaimStatus.Settled) claim.Status = ClaimStatus.Settled;
            else if (to == ClaimStatus.ReturnedForCorrection)
            {
                claim.Status = ClaimStatus.ReturnedForCorrection;
                claim.Notes = notes;
            }
            else
            {
                // default: keep current if unknown
            }

            await _db.SaveChangesAsync();
            TempData["toast"] = $"Claim {id} → {claim.Status}";
            return RedirectToAction(nameof(Index));
        }

        // helper
        private static string ToPrettyMonth(string yyyyMm) =>
            System.DateTime.TryParse(yyyyMm + "-01", out var dt) ? dt.ToString("MMM yyyy") : yyyyMm;
    }
}
