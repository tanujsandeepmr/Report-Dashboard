using Microsoft.EntityFrameworkCore;
using ReportsApp.Models;

namespace ReportsApp.Data
{
    public class ReportDbContext : DbContext
    {
        public ReportDbContext(DbContextOptions<ReportDbContext> options)
            : base(options)
        {
        }

        // ? use same table name as actual DB table (don't recreate it)
        public DbSet<SessionAuthorizeAttribute> FIRs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ? Tell EF that FIR is already in the database
            modelBuilder.Entity<SessionAuthorizeAttribute>().ToTable("t_fir_registration", t => t.ExcludeFromMigrations());
        }



        public DbSet<NCLReport> NCLReports { get; set; } = null!;
    }
}