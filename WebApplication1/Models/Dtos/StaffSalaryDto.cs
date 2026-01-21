using System;

namespace WebApplication1.Models.Dtos
{
    public class StaffSalaryDto
    {
        public Guid StaffSalaryId { get; set; }
        public Guid StaffId { get; set; }
        public string StaffName { get; set; }
        public Guid SalonId { get; set; }
        public Guid BranchId { get; set; }
        public DateTime SalaryMonth { get; set; }

        public decimal BaseSalary { get; set; }
        public decimal Overtime { get; set; }
        public decimal Allowance { get; set; }
        public decimal Deduction { get; set; }
        public decimal AdvancedPaid { get; set; }  // NEW: Advanced Paid

        public decimal GrossSalary { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Outstanding { get; set; }

        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
