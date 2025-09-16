using System;
using System.Collections.Generic;


namespace ContractClaimsPrototype.Models
{
    public class ClaimListItemVM
    {
        public int Id { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public string Programme { get; set; } = string.Empty;
        public string Month { get; set; } = string.Empty; // e.g. "Aug 2025"
        public decimal Amount { get; set; }
        public ClaimStatus Status { get; set; }
        public DateTime LastUpdated { get; set; }
    }


    public class ClaimDetailsVM
    {
        public int Id { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public string LecturerNumber { get; set; } = string.Empty;
        public string Programme { get; set; } = string.Empty;
        public string Month { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public ClaimStatus Status { get; set; }
        public List<string> Documents { get; set; } = new();
        public List<TimelineItem> Timeline { get; set; } = new();
    }


    public class TimelineItem
    {
        public DateTime When { get; set; }
        public string Actor { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty; // Submitted, Verified, etc.
        public string? Note { get; set; }
    }


    public class SubmitClaimVM
    {
        public string LecturerName { get; set; } = string.Empty;
        public string LecturerNumber { get; set; } = string.Empty;
        public string Programme { get; set; } = string.Empty;
        public string Month { get; set; } = string.Empty; // picker text for prototype
        public decimal Hours { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount => Math.Round(Hours * Rate, 2);
        public string Notes { get; set; } = string.Empty;
    }
}