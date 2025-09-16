using System;
using System.Collections.Generic;
using System.Linq;
using ContractClaimsPrototype.Models;

namespace ContractClaimsPrototype.Services
{
    /// <summary>
    /// In-memory data source for the front-end prototype (no persistence).
    /// Provides a single source of truth to keep the UI consistent.
    /// </summary>
    public class FakeDataService
    {
        private readonly List<ClaimListItemVM> _claims;
        private readonly Dictionary<int, ClaimDetailsVM> _details;

        public FakeDataService()
        {
            _claims = new List<ClaimListItemVM>
            {
                new()
                {
                    Id = 101, LecturerName = "Ntando Mahali", Programme = "INSY7314",
                    Month = "Aug 2025", Amount = 7800m, Status = ClaimStatus.UnderReview,
                    LastUpdated = DateTime.Now.AddDays(-1)
                },
                new()
                {
                    Id = 102, LecturerName = "John Dlamini", Programme = "CS101",
                    Month = "Aug 2025", Amount = 5200m, Status = ClaimStatus.Submitted,
                    LastUpdated = DateTime.Now.AddDays(-2)
                },
                new()
                {
                    Id = 103, LecturerName = "Aisha Patel", Programme = "DB200",
                    Month = "Jul 2025", Amount = 9100m, Status = ClaimStatus.Approved,
                    LastUpdated = DateTime.Now.AddDays(-6)
                }
            };

            _details = _claims.ToDictionary(
                c => c.Id,
                c => new ClaimDetailsVM
                {
                    Id = c.Id,
                    LecturerName = c.LecturerName,
                    LecturerNumber = c.Id.ToString(),
                    Programme = c.Programme,
                    Month = c.Month,
                    Amount = c.Amount,
                    Status = c.Status,
                    Documents = new List<string> { "Timesheet_Aug.pdf", "ProofOfTeaching.zip" },
                    Timeline = new List<TimelineItem>
                    {
                        new()
                        {
                            When = DateTime.Now.AddDays(-10),
                            Actor = c.LecturerName,
                            Action = "Created",
                            Note = "Initial draft"
                        },
                        new()
                        {
                            When = DateTime.Now.AddDays(-8),
                            Actor = c.LecturerName,
                            Action = "Submitted",
                            Note = "Ready for review"
                        },
                        new()
                        {
                            When = DateTime.Now.AddDays(-2),
                            Actor = "Programme Coordinator",
                            Action = c.Status >= ClaimStatus.UnderReview ? "Under Review" : "Queued"
                        }
                    }
                }
            );
        }

        /// <summary>
        /// Returns claims ordered by most recently updated.
        /// </summary>
        public IEnumerable<ClaimListItemVM> ListClaims() =>
            _claims.OrderByDescending(c => c.LastUpdated);

        /// <summary>
        /// Gets details for a specific claim; returns null if not found.
        /// </summary>
        public ClaimDetailsVM? GetDetails(int id) =>
            _details.TryGetValue(id, out var d) ? d : null;

        /// <summary>
        /// Adds a document to a claim and records the action in the timeline.
        /// </summary>
        public void AddDocument(int id, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return;
            if (!_details.TryGetValue(id, out var d)) return;

            d.Documents.Add(fileName);
            d.Timeline.Add(new TimelineItem
            {
                When = DateTime.Now,
                Actor = d.LecturerName,
                Action = "Uploaded Document",
                Note = fileName
            });
        }

        /// <summary>
        /// Adds a new claim (Submitted state) and creates a timeline entry.
        /// </summary>
        public ClaimListItemVM Add(SubmitClaimVM vm)
        {
            var id = _claims.Max(c => c.Id) + 1;

            var item = new ClaimListItemVM
            {
                Id = id,
                LecturerName = vm.LecturerName,
                Programme = vm.Programme,
                Month = vm.Month,
                Amount = vm.Amount,
                Status = ClaimStatus.Submitted,
                LastUpdated = DateTime.Now
            };

            _claims.Add(item);

            _details[id] = new ClaimDetailsVM
            {
                Id = id,
                LecturerName = vm.LecturerName,
                LecturerNumber = vm.LecturerNumber,
                Programme = vm.Programme,
                Month = vm.Month,
                Amount = vm.Amount,
                Status = ClaimStatus.Submitted,
                Documents = new List<string>(),
                Timeline = new List<TimelineItem>
                {
                    new() { When = DateTime.Now, Actor = vm.LecturerName, Action = "Submitted" }
                }
            };

            return item;
        }

        /// <summary>
        /// Transitions a claim to a new status, updates the timeline,
        /// and keeps the list view in sync. No-op if the claim doesn't exist.
        /// </summary>
        public void Transition(int id, ClaimStatus to)
        {
            if (!_details.TryGetValue(id, out var d)) return;

            d.Status = to;
            d.Timeline.Add(new TimelineItem
            {
                When = DateTime.Now,
                Actor = "System",
                Action = to.ToString()
            });

            var li = _claims.FirstOrDefault(c => c.Id == id);
            if (li is not null)
            {
                li.Status = to;
                li.LastUpdated = DateTime.Now;
            }
        }
    }
}
