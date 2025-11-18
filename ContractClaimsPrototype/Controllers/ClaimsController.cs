using ContractClaimsPrototype.Data;
using ContractClaimsPrototype.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Threading.Tasks;

namespace ContractClaimsPrototype.Controllers
{
    public class ClaimsController : Controller
    {
        private readonly CmcsDbContext _db;
        private readonly long _maxBytes = 10 * 1024 * 1024; // 10MB
        private static readonly string[] _allowed = { ".pdf", ".docx", ".xlsx" };

        public ClaimsController(CmcsDbContext db)
        {
            _db = db;
        }

        // =======================
        // Track list for any role
        // =======================
        public async Task<IActionResult> Track()
        {
            var rows = await _db.Claims
                .Include(c => c.Lecturer)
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
                .ToListAsync();

            // 👇 You can keep this as-is
            ViewBag.HasClaims = rows.Any();
            ViewBag.NewClaimUrl = Url.Action("Submit", "Claims");

            return View(rows);
        }


        // =================
        // Details timeline
        // =================
        public async Task<IActionResult> Details(long id)
        {
            var claim = await _db.Claims
                .AsNoTracking()
                .Include(c => c.Lecturer)
                .Include(c => c.Documents)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (claim == null) return NotFound();

            var vm = new ClaimDetailsVM
            {
                Id = claim.Id,
                LecturerName = claim.Lecturer?.FullName ?? "(no lecturer)",
                LecturerNumber = claim.Lecturer?.LecturerNumber ?? string.Empty,
                Programme = claim.Programme,
                Month = ToPrettyMonth(claim.Month),
                Amount = claim.Amount,
                Status = claim.Status,
                Documents = (claim.Documents ?? Array.Empty<SupportingDocument>())
                    .OrderBy(d => d.FileName)
                    .Select(d => d.FileName)
                    .ToList(),
                Timeline = BuildTimeline(claim)
            };


            return View(vm);
        }


        // ======================
        // Lecturer: submit claim
        // ======================
        [HttpGet]
        public IActionResult Submit() => View(new SubmitClaimVM());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(SubmitClaimVM vm, List<IFormFile> files)
        {
            if (!ModelState.IsValid)
                return View(vm);

            // Resolve/create Lecturer by number
            var lecturer = await _db.Lecturers
                .FirstOrDefaultAsync(l => l.LecturerNumber == vm.LecturerNumber);

            if (lecturer == null)
            {
                lecturer = new Lecturer
                {
                    FullName = vm.LecturerName,
                    LecturerNumber = vm.LecturerNumber
                };
                _db.Lecturers.Add(lecturer);
                await _db.SaveChangesAsync();
            }

            // Normalise month
            var monthCanonical = ToCanonicalMonth(vm.Month);

            // Create claim
            var claim = new Claim
            {
                LecturerId = lecturer.Id,
                Programme = vm.Programme,
                Month = monthCanonical,
                Amount = vm.Amount,
                Status = ClaimStatus.Submitted,
                SubmittedAt = DateTime.UtcNow,
                Notes = vm.Notes
            };
            _db.Claims.Add(claim);
            await _db.SaveChangesAsync();

            // Save supporting documents
            await SaveUploads(claim.Id, files);

            TempData["toast"] = $"Claim {claim.Id} submitted";
            return RedirectToAction(nameof(Details), new { id = claim.Id });
        }

        // ==============================================
        // Lecturer: upload supporting docs 
        // ==============================================
        [HttpGet]
        public async Task<IActionResult> Upload(int id)
        {
            var claim = await _db.Claims.Include(c => c.Lecturer).FirstOrDefaultAsync(c => c.Id == id);
            if (claim == null) return NotFound();

            var vm = new ClaimDetailsVM
            {
                Id = claim.Id,
                LecturerName = claim.Lecturer.FullName,
                LecturerNumber = claim.Lecturer.LecturerNumber ?? "",
                Programme = claim.Programme,
                Month = ToPrettyMonth(claim.Month),
                Amount = claim.Amount,
                Status = claim.Status,
                Documents = await _db.SupportingDocuments
                    .Where(d => d.ClaimId == id)
                    .OrderBy(d => d.FileName)
                    .Select(d => d.FileName)
                    .ToListAsync(),
                Timeline = BuildTimeline(claim)
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(int id, List<IFormFile> files)
        {
            var claim = await _db.Claims.FindAsync(id);
            if (claim == null) return NotFound();

            await SaveUploads(id, files);
            TempData["toast"] = $"Document(s) added.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // ==============================
        // Coordinator/Manager: Review
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(int id, string decision, string? notes)
        {
            var claim = await _db.Claims.FindAsync(id);
            if (claim == null) return NotFound();

            if (string.Equals(decision, "approve", StringComparison.OrdinalIgnoreCase))
            {
                claim.Status = ClaimStatus.Approved;
                claim.ApprovedBy = User?.Identity?.Name ?? "Coordinator";
                claim.ApprovedAt = DateTime.UtcNow;
            }
            else if (string.Equals(decision, "reject", StringComparison.OrdinalIgnoreCase))
            {
                // Map "Reject" action to ReturnedForCorrection
                claim.Status = ClaimStatus.ReturnedForCorrection;
                claim.Notes = notes;
                claim.ApprovedBy = User?.Identity?.Name ?? "Coordinator";
                claim.ApprovedAt = DateTime.UtcNow;
            }

            else
            {
                claim.Status = ClaimStatus.UnderReview;
            }

            await _db.SaveChangesAsync();
            TempData["toast"] = $"Claim {id} set to {claim.Status}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // ==============
        // Helper methods
        // ==============
        private static string ToPrettyMonth(string yyyyMm)
        {
            if (DateTime.TryParse(yyyyMm + "-01", out var dt))
                return dt.ToString("MMM yyyy");
            return yyyyMm;
        }

        private static string ToCanonicalMonth(string pretty)
        {
            if (DateTime.TryParse("01 " + pretty, out var dt))
                return dt.ToString("yyyy-MM");
            return pretty;
        }

        private static List<TimelineItem> BuildTimeline(Claim c)
        {
            var list = new List<TimelineItem>
    {
        new TimelineItem
        {
            When = c.SubmittedAt,
            Actor = c.Lecturer?.FullName ?? "Lecturer",
            Action = "Submitted",
            Note = c.Notes
        }
    };

            if (c.Status == ClaimStatus.UnderReview)
                list.Add(new TimelineItem
                {
                    When = c.ApprovedAt ?? c.SubmittedAt,
                    Actor = c.ApprovedBy ?? "Coordinator",
                    Action = "Under Review"
                });

            if (c.Status == ClaimStatus.Verified)
                list.Add(new TimelineItem
                {
                    When = c.ApprovedAt ?? DateTime.UtcNow,
                    Actor = c.ApprovedBy ?? "Verifier",
                    Action = "Verified"
                });

            if (c.Status == ClaimStatus.Approved)
                list.Add(new TimelineItem
                {
                    When = c.ApprovedAt ?? DateTime.UtcNow,
                    Actor = c.ApprovedBy ?? "Coordinator",
                    Action = "Approved"
                });

            if (c.Status == ClaimStatus.Settled)
                list.Add(new TimelineItem
                {
                    When = c.ApprovedAt ?? DateTime.UtcNow,
                    Actor = c.ApprovedBy ?? "Finance",
                    Action = "Settled / Paid"
                });

            if (c.Status == ClaimStatus.ReturnedForCorrection)
                list.Add(new TimelineItem
                {
                    When = c.ApprovedAt ?? DateTime.UtcNow,
                    Actor = c.ApprovedBy ?? "Coordinator",
                    Action = "Returned for Correction",
                    Note = c.Notes
                });

            return list;
        }


        private async Task SaveUploads(int claimId, List<IFormFile> files)
        {
            var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadRoot);

            foreach (var f in files ?? new List<IFormFile>())
            {
                if (f.Length <= 0 || f.Length > _maxBytes) continue;
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                if (!_allowed.Contains(ext)) continue;

                var safeName = $"{Guid.NewGuid():N}{ext}";
                var savePath = Path.Combine(uploadRoot, safeName);

                using (var stream = System.IO.File.Create(savePath))
                    await f.CopyToAsync(stream);

                _db.SupportingDocuments.Add(new SupportingDocument
                {
                    ClaimId = claimId,
                    FileName = f.FileName,
                    FilePath = $"/uploads/{safeName}",
                    FileType = ext,
                    FileSizeBytes = f.Length
                });
            }
            await _db.SaveChangesAsync();
        }
    }
}
