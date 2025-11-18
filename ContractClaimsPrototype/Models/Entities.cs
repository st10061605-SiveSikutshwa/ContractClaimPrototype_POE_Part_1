using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore; // for [Precision]

namespace ContractClaimsPrototype.Models
{
    public class Lecturer
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(40)]
        public string? LecturerNumber { get; set; }

        [EmailAddress, StringLength(200)]
        public string? Email { get; set; }

        public ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }

    public class Claim
    {
        public int Id { get; set; }

        [Required]
        public int LecturerId { get; set; }
        public Lecturer Lecturer { get; set; } = null!;

        [Required, StringLength(50)]
        public string Programme { get; set; } = string.Empty;

        // YYYY-MM with a valid month (01–12)
        [Required, RegularExpression(@"^\d{4}\-(0[1-9]|1[0-2])$",
            ErrorMessage = "Use format YYYY-MM with a valid month (01–12).")]
        public string Month { get; set; } = string.Empty;

        [Precision(12, 2)]
        [Range(0, 999999999999.99)]
        public decimal Amount { get; set; }

        // Uses ClaimStatus enum from elsewhere in Models
        public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        [StringLength(120)]
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public ICollection<SupportingDocument> Documents { get; set; } = new List<SupportingDocument>();
    }

    public class SupportingDocument
    {
        public int Id { get; set; }

        [Required]
        public int ClaimId { get; set; }
        public Claim Claim { get; set; } = null!;

        [Required, StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required, StringLength(400)]
        public string FilePath { get; set; } = string.Empty; // e.g. /uploads/abc.pdf

        [Required, StringLength(20)]
        public string FileType { get; set; } = string.Empty; // .pdf/.docx/.xlsx

        [Range(0, 10 * 1024 * 1024)]
        public long FileSizeBytes { get; set; }
    }
}
