using System.ComponentModel.DataAnnotations;

namespace E_project.Models
{
    public class RechargeViewModel
    {
        [Required]
        [Display(Name = "Mobile Number")]
        [StringLength(10, MinimumLength = 10)]
        public string MobileNumber { get; set; }
    }

    public class SelectPlanViewModel
    {
        public string MobileNumber { get; set; }
        public List<RechargePlan> TopUpPlans { get; set; } = new();
        public List<RechargePlan> SpecialPlans { get; set; } = new();
    }

    public class ConfirmRechargeViewModel
    {
        public int PlanId { get; set; }
        public string MobileNumber { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
        public string Validity { get; set; }
        public string PlanType { get; set; }
    }
}
