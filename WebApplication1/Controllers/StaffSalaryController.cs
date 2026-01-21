using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/staffsalary")]
    public class StaffSalaryController : ApiController
    {

        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        // ---------------- Get All Staff ----------------
        [HttpGet]
        [Route("staff")]
        public IHttpActionResult GetAllStaff()
        {
            var staffList = db.Staffs.Select(s => new StaffDto
            {
                StaffId = s.StaffId,
                FullName = s.FullName,
                PhoneNumber = s.PhoneNumber,
                Email = s.Email,
                IsActive = s.IsActive ?? false,
                DateOfJoining = s.DateOfJoining
            }).ToList();

            return Ok(staffList);
        }

        // ---------------- Helpers ----------------
        private static decimal ComputeGross(decimal baseSalary, decimal? overtime, decimal? allowance, decimal? deduction)
        {
            var ot = overtime ?? 0m;
            var allow = allowance ?? 0m;
            var ded = deduction ?? 0m;
            return baseSalary + ot + allow - ded;
        }

        private static decimal ComputeOutstanding(decimal gross, decimal? paid, decimal? advanced)
        {
            return gross - (paid ?? 0m) - (advanced ?? 0m);
        }

        private static void RecomputeSalaryNumbers(StaffSalary s)
        {
            s.GrossSalary = ComputeGross(s.BaseSalary, s.Overtime, s.Allowance, s.Deduction);
            s.Outstanding = ComputeOutstanding(s.GrossSalary, s.PaidAmount, s.AdvancedPaid);
        }

        private static void UpdateDerivedAndStatus(StaffSalary s)
        {
            RecomputeSalaryNumbers(s);
            if (!string.Equals(s.Status, "Locked", StringComparison.OrdinalIgnoreCase))
            {
                // Auto-complete when outstanding <= 0
                s.Status = (s.Outstanding <= 0m)
                    ? "Completed"
                    : (string.IsNullOrWhiteSpace(s.Status) ? "Pending" : s.Status);
            }
        }

        private bool IsMonthLocked(DateTime salaryMonth)
        {
            var start = new DateTime(salaryMonth.Year, salaryMonth.Month, 1);
            var end = start.AddMonths(1);
            return db.StaffSalaries.Any(x => x.SalaryMonth >= start && x.SalaryMonth < end &&
                                             x.Status == "Locked");
        }

        // ---------------- Get Salary Details (month + optional staff) ----------------
        [HttpGet, Route("")]
        public IHttpActionResult GetSalaryDetails(DateTime salaryMonth, Guid? staffId = null)
        {
            var start = new DateTime(salaryMonth.Year, salaryMonth.Month, 1);
            var end = start.AddMonths(1);

            var query = db.StaffSalaries
                .Include(s => s.Staff)
                .Where(s => s.SalaryMonth >= start && s.SalaryMonth < end);

            if (staffId.HasValue)
                query = query.Where(s => s.StaffId == staffId.Value);

            var list = query.Select(s => new StaffSalaryDto
            {
                StaffSalaryId = s.StaffSalaryId,
                StaffId = s.StaffId,
                StaffName = s.Staff.FullName,
                SalonId = s.SalonId,
                BranchId = s.BranchId,
                SalaryMonth = s.SalaryMonth,
                BaseSalary = s.BaseSalary,
                Overtime = s.Overtime ?? 0,
                Allowance = s.Allowance ?? 0,
                Deduction = s.Deduction ?? 0,
                AdvancedPaid = s.AdvancedPaid,
                GrossSalary = s.GrossSalary,
                PaidAmount = s.PaidAmount ?? 0,
                Outstanding = s.Outstanding ?? 0,
                Status = s.Status,
                CreatedAt = s.CreatedAt ?? DateTime.Now,
                UpdatedAt = s.UpdatedAt ?? DateTime.Now
            }).ToList();

            return Ok(list);
        }

        // ---------------- Create Staff Salary ----------------
        [HttpPost, Route("")]
        public IHttpActionResult CreateStaffSalary([FromBody] StaffSalaryDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!db.Staffs.Any(s => s.StaffId == dto.StaffId))
                return BadRequest("StaffId does not exist");

            if (IsMonthLocked(dto.SalaryMonth))
                return BadRequest("This month is locked. You cannot add salaries.");

            var salary = new StaffSalary
            {
                StaffSalaryId = Guid.NewGuid(),
                StaffId = dto.StaffId,
                SalonId = dto.SalonId,
                BranchId = dto.BranchId,
                SalaryMonth = dto.SalaryMonth,
                BaseSalary = dto.BaseSalary,
                Overtime = dto.Overtime,
                Allowance = dto.Allowance,
                Deduction = dto.Deduction,
                AdvancedPaid = dto.AdvancedPaid,
                PaidAmount = dto.PaidAmount,
                Status = dto.Status ?? "Pending",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
                // OPTIONAL: PaymentMethod = dto.PaymentMethod;
            };

            UpdateDerivedAndStatus(salary);

            db.StaffSalaries.Add(salary);
            db.SaveChanges();

            return Ok(new { Message = "Staff salary added", StaffSalaryId = salary.StaffSalaryId });
        }

        // ---------------- Update Staff Salary ----------------
        [HttpPut, Route("{id:guid}")]
        public IHttpActionResult UpdateStaffSalary(Guid id, [FromBody] StaffSalaryDto dto)
        {
            var salary = db.StaffSalaries.Find(id);
            if (salary == null) return NotFound();

            if (string.Equals(salary.Status, "Locked", StringComparison.OrdinalIgnoreCase))
                return BadRequest("This salary is locked and cannot be modified.");

            if (IsMonthLocked(salary.SalaryMonth))
                return BadRequest("This month is locked. You cannot modify salaries.");

            salary.StaffId = dto.StaffId;
            salary.SalonId = dto.SalonId;
            salary.BranchId = dto.BranchId;
            salary.SalaryMonth = dto.SalaryMonth;
            salary.BaseSalary = dto.BaseSalary;
            salary.Overtime = dto.Overtime;
            salary.Allowance = dto.Allowance;
            salary.Deduction = dto.Deduction;
            salary.AdvancedPaid = dto.AdvancedPaid;
            salary.PaidAmount = dto.PaidAmount;
            salary.Status = dto.Status ?? salary.Status;
            salary.UpdatedAt = DateTime.Now;
            // OPTIONAL: salary.PaymentMethod = dto.PaymentMethod;

            UpdateDerivedAndStatus(salary);

            db.SaveChanges();
            return Ok("Staff salary updated successfully");
        }

        // ---------------- Delete Staff Salary ----------------
        [HttpDelete, Route("{id:guid}")]
        public IHttpActionResult DeleteStaffSalary(Guid id)
        {
            var salary = db.StaffSalaries.Find(id);
            if (salary == null) return NotFound();

            if (string.Equals(salary.Status, "Locked", StringComparison.OrdinalIgnoreCase))
                return BadRequest("This salary is locked and cannot be deleted.");

            if (IsMonthLocked(salary.SalaryMonth))
                return BadRequest("This month is locked. You cannot delete salaries.");

            db.StaffSalaries.Remove(salary);
            db.SaveChanges();
            return Ok("Staff salary deleted successfully");
        }

        // ---------------- Get Salary By Month (single-day equality) ----------------
        [HttpGet, Route("by-month")]
        public IHttpActionResult GetSalaryByMonth(DateTime salaryMonth)
        {
            var day = salaryMonth.Date;
            var nextDay = day.AddDays(1);

            var salaries = db.StaffSalaries
                .Include(s => s.Staff)
                .Where(s => s.SalaryMonth >= day && s.SalaryMonth < nextDay)
                .Select(s => new StaffSalaryDto
                {
                    StaffSalaryId = s.StaffSalaryId,
                    StaffId = s.StaffId,
                    StaffName = s.Staff.FullName,
                    SalonId = s.SalonId,
                    BranchId = s.BranchId,
                    SalaryMonth = s.SalaryMonth,
                    BaseSalary = s.BaseSalary,
                    Overtime = s.Overtime ?? 0,
                    Allowance = s.Allowance ?? 0,
                    Deduction = s.Deduction ?? 0,
                    AdvancedPaid = s.AdvancedPaid,
                    GrossSalary = s.GrossSalary,
                    PaidAmount = s.PaidAmount ?? 0,
                    Outstanding = s.Outstanding ?? 0,
                    Status = s.Status,
                    CreatedAt = s.CreatedAt ?? DateTime.Now,
                    UpdatedAt = s.UpdatedAt ?? DateTime.Now
                }).ToList();

            return Ok(salaries);
        }

        // ---------------- Lock/Unlock month (soft lock via Status) ----------------
        [HttpPut, Route("lock")]
        public IHttpActionResult LockMonth(DateTime salaryMonth, bool isLocked = true)
        {
            var start = new DateTime(salaryMonth.Year, salaryMonth.Month, 1);
            var end = start.AddMonths(1);

            var items = db.StaffSalaries.Where(s => s.SalaryMonth >= start && s.SalaryMonth < end).ToList();
            if (!items.Any()) return Ok("No salaries to update for that month.");

            foreach (var s in items)
            {
                s.Status = isLocked ? "Locked" : (s.Status == "Locked" ? "Pending" : s.Status);
                s.UpdatedAt = DateTime.Now;
            }

            db.SaveChanges();
            return Ok(isLocked ? "Month locked." : "Month unlocked.");
        }
    }
}
