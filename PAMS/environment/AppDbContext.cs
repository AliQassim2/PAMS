using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PAMS.Models;

namespace PAMS.environment
{
    public class AppDbContext : DbContext
    {
        public DbSet<BeneficiaryModel> Beneficiaries { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
                .UseSqlServer(DB.ConnectionString)
                .AddInterceptors(new SessionUserInterceptor());
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // The table has an audit trigger; tell EF so it doesn't use OUTPUT without INTO on save.
            modelBuilder.Entity<BeneficiaryModel>().ToTable("Beneficiaries", t => t.HasTrigger("trg_Beneficiaries_Audit"));
        }

        /// <summary>Same as DB.cs: put the logged-in user in SESSION_CONTEXT for the audit triggers.</summary>
        private sealed class SessionUserInterceptor : DbConnectionInterceptor
        {
            public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) =>
                DB.SetSessionUser(connection, DB.CurrentUserId);

            public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData,
                CancellationToken cancellationToken = default)
            {
                DB.SetSessionUser(connection, DB.CurrentUserId);
                return Task.CompletedTask;
            }
        }
    }
}
