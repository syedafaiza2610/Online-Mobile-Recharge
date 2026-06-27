using Microsoft.EntityFrameworkCore;

namespace E_project.Models
{
    public class MyDbContext : DbContext
    {
        public MyDbContext(DbContextOptions<MyDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<RechargePlan> RechargePlans { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<PostPaidBill> PostPaidBills { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<ContactUs> ContactUss { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // RechargePlan.Amount
            modelBuilder.Entity<RechargePlan>()
                .Property(r => r.Amount)
                .HasPrecision(10, 2);

            // Transaction.Amount
            modelBuilder.Entity<Transaction>()
                .Property(t => t.Amount)
                .HasPrecision(10, 2);

            // PostPaidBill.BillAmount
            modelBuilder.Entity<PostPaidBill>()
                .Property(p => p.BillAmount)
                .HasPrecision(10, 2);
        }
    }
}
