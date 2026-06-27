using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace E_project.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 10)]
        public string MobileNumber { get; set; } = "";

        [Required]
        public string Password { get; set; } = "";

        public string? FullName { get; set; }      // Optional
        public string? Email { get; set; }         // Optional
        public bool DoNotDisturb { get; set; }
        public string? CallerTune { get; set; }    // Optional

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    public class Admin
    {
        [Key]
        public int AdminId { get; set; }

        [Required]
        public string Username { get; set; }

        [Required]
        public string Password { get; set; }
    }
    public class RechargePlan
    {
        [Key]
        public int PlanId { get; set; }

        [Required]
        public string PlanType { get; set; }

        public decimal Amount { get; set; }
        public string Description { get; set; }
        public string Validity { get; set; }

        // Optional: if you want to see which transactions used this plan
        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
    public class Transaction
    {
        [Key]
        public int TransactionId { get; set; }

        [Required]
        [StringLength(10)]
        public string MobileNumber { get; set; }

        public decimal Amount { get; set; }

        public string TransactionType { get; set; }

        public DateTime TransactionDate { get; set; }

        public string PaymentStatus { get; set; }

        public string ReferenceNumber { get; set; }

        // ── Add these two ────────────────────────────────
        public int? RechargePlanId { get; set; }           // Foreign key (nullable is safer)

        [ForeignKey(nameof(RechargePlanId))]
        public RechargePlan RechargePlan { get; set; }     // Navigation property
    }
    public class PostPaidBill
    {
        [Key]
        public int BillId { get; set; }

        [Required]
        [StringLength(10)]
        public string MobileNumber { get; set; }

        [Required]
        [Range(1, 100000)]
        public decimal BillAmount { get; set; }

        [Required]
        public DateTime BillDate { get; set; }

        [Required]
        public string PaymentMode { get; set; }

        public bool IsPaid { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Now;
    }
    public class Feedback
    {
        [Key]
        public int FeedbackId { get; set; }

        public string Name { get; set; }

        public string Email { get; set; }

        [Required]
        public string Message { get; set; }

        public DateTime FeedbackDate { get; set; }
    }

    public class ContactUs
    {
        [Key]
        public int ContactId { get; set; }


        [Required]
        public string Address { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Message { get; set; }
    }

    public class DashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalRecharges { get; set; }
        public int TotalBills { get; set; }
        public int TotalFeedbacks { get; set; }

        public List<User> RecentUsers { get; set; }
        public List<Transaction> RecentTransactions { get; set; }

        // 👉 ADD THESE (your error is here)
        public List<PostPaidBill> RecentBills { get; set; }
        public List<Feedback> RecentFeedbacks { get; set; }
        public List<ContactUs> RecentContacts { get; set; }
    }



}
