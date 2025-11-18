using Microsoft.EntityFrameworkCore;
using ContractClaimsPrototype.Models;

namespace ContractClaimsPrototype.Data
{
    public class CmcsDbContext : DbContext
    {
        public CmcsDbContext(DbContextOptions<CmcsDbContext> options) : base(options) { }

        public DbSet<Lecturer> Lecturers => Set<Lecturer>();
        public DbSet<Claim> Claims => Set<Claim>();
        public DbSet<SupportingDocument> SupportingDocuments => Set<SupportingDocument>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            // OPTIONAL: if you kept [Precision] on Amount, do NOT keep the next line.
            // Otherwise uncomment this line and remove the [Precision] attribute.
            // b.Entity<Claim>().Property(x => x.Amount).HasColumnType("decimal(12,2)");

            // Helpful indexes
            b.Entity<Lecturer>().HasIndex(x => x.LecturerNumber).IsUnique(false);
            b.Entity<Lecturer>().HasIndex(x => x.Email).IsUnique(false);
            b.Entity<Claim>().HasIndex(c => new { c.Month, c.Programme });

            // Cascade delete documents when a claim is deleted
            b.Entity<SupportingDocument>()
             .HasOne(d => d.Claim)
             .WithMany(c => c.Documents)
             .HasForeignKey(d => d.ClaimId)
             .OnDelete(DeleteBehavior.Cascade);

            base.OnModelCreating(b);
        }
    }
}
