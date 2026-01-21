using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/customers")]
    public class CustomerController : ApiController
    {
        private readonly GlamoraaEntities1 _db = new GlamoraaEntities1();  // Ensure DB context is correctly initialized

        // GET /api/customers
        [HttpGet, Route("")]
        public async Task<IHttpActionResult> GetCustomers(
            string name = null,
            string phoneNumber = null,
            string status = null)
        {
            IQueryable<SalonCustomer> q = _db.SalonCustomers
                .AsNoTracking()
                .Where(c => c.Status == "Active");

            if (!string.IsNullOrWhiteSpace(status))
            {
                q = q.Where(c => c.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                q = q.Where(c => c.FullName.Contains(name.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(phoneNumber))
            {
                q = q.Where(c => c.PhoneNumber.Contains(phoneNumber.Trim()));
            }

            var customers = await q
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.PhoneNumber,
                    Email = c.PlatformCustomer != null ? c.PlatformCustomer.Email : null,
                    c.CreatedAt,
                    c.Gender,
                    c.IsMember,
                    c.LastVisitDate,
                    c.AmountSpent,
                    c.Status,
                    c.LoyaltyPoints,
                    c.MembershipId
                })
                .ToListAsync();

            return Ok(customers);  // Return filtered customers
        }

        // GET /api/customers/{id}
        [HttpGet, Route("{id:guid}")]
        public async Task<IHttpActionResult> GetCustomerById(Guid id)
        {
            var customer = await _db.SalonCustomers
                .AsNoTracking()
                .Where(c => c.CustomerId == id)
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.PhoneNumber,
                    Email = c.PlatformCustomer != null ? c.PlatformCustomer.Email : null,
                    c.CreatedAt,
                    c.Gender,
                    c.IsMember,
                    c.LastVisitDate,
                    c.AmountSpent,
                    c.Status,
                    c.LoyaltyPoints,
                    c.MembershipId
                })
                .FirstOrDefaultAsync();

            if (customer == null) return NotFound();  // Return 404 if customer not found
            return Ok(customer);  // Return the found customer
        }

        // POST /api/customers
        [HttpPost, Route("")]
        public async Task<IHttpActionResult> AddCustomer([FromBody] CustomerDto customerDto)
        {
            if (customerDto == null) return BadRequest("Customer data cannot be empty.");
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var phone = (customerDto.PhoneNumber ?? "").Trim();
            if (string.IsNullOrEmpty(phone)) return BadRequest("Phone number is required.");

            var salonId = new Guid("00000000-0000-0000-0000-000000000021");

            var existsInSalon = await _db.SalonCustomers
                .AnyAsync(x => x.SalonId == salonId && x.PhoneNumber == phone && x.Status == "Active");
            if (existsInSalon)
                return Content(HttpStatusCode.Conflict, "Phone number already exists in salon.");

            var platformCustomer = await _db.PlatformCustomers.FirstOrDefaultAsync(p => p.PhoneNumber == phone);
            if (platformCustomer == null)
            {
                platformCustomer = new PlatformCustomer
                {
                    CustomerId = Guid.NewGuid(),
                    FullName = customerDto.FullName?.Trim(),
                    PhoneNumber = phone,
                    Email = customerDto.Email?.Trim(),
                    Gender = customerDto.Gender,
                    CreatedAt = DateTime.UtcNow,
                    Status = "Active",
                    TermsAccepted = true
                };
                _db.PlatformCustomers.Add(platformCustomer);
                await _db.SaveChangesAsync();
            }

            var newCustomer = new SalonCustomer
            {
                CustomerId = Guid.NewGuid(),
                FullName = customerDto.FullName?.Trim(),
                PhoneNumber = phone,
                Gender = customerDto.Gender,
                IsMember = customerDto.IsMember,
                LastVisitDate = customerDto.LastVisitDate,
                AmountSpent = Math.Max(0m, customerDto.AmountSpent),
                Status = string.IsNullOrWhiteSpace(customerDto.Status) ? "Active" : customerDto.Status.Trim(),
                LoyaltyPoints = 0,
                SalonId = salonId,
                PlatformCustomerId = platformCustomer.CustomerId,
                CreatedAt = DateTime.UtcNow
            };

            _db.SalonCustomers.Add(newCustomer);
            await _db.SaveChangesAsync();

            return CreatedAtRoute("DefaultApi", new { id = newCustomer.CustomerId }, new { newCustomer.CustomerId, Message = "Customer added successfully." });
        }

        // PUT /api/customers/{id}
        [HttpPut, Route("{id:guid}")]
        public async Task<IHttpActionResult> UpdateCustomer(Guid id, [FromBody] CustomerDto customerDto)
        {
            if (customerDto == null) return BadRequest("Customer data cannot be empty.");
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var customer = await _db.SalonCustomers.FirstOrDefaultAsync(c => c.CustomerId == id);
            if (customer == null) return NotFound();

            var phone = (customerDto.PhoneNumber ?? "").Trim();
            if (string.IsNullOrEmpty(phone)) return BadRequest("Phone number is required.");

            var phoneTaken = await _db.SalonCustomers.AnyAsync(c =>
                c.SalonId == customer.SalonId &&
                c.PhoneNumber == phone &&
                c.CustomerId != id &&
                c.Status == "Active");
            if (phoneTaken)
                return Content(HttpStatusCode.Conflict, "Phone number already exists in salon.");

            customer.FullName = customerDto.FullName?.Trim();
            customer.PhoneNumber = phone;
            customer.Gender = customerDto.Gender;
            customer.IsMember = customerDto.IsMember;
            customer.LastVisitDate = customerDto.LastVisitDate;
            customer.AmountSpent = Math.Max(0m, customerDto.AmountSpent);
            customer.Status = string.IsNullOrWhiteSpace(customerDto.Status) ? customer.Status : customerDto.Status.Trim();
            customer.MembershipId = customerDto.MembershipId;

            await _db.SaveChangesAsync();

            return Ok(new { customer.CustomerId, Message = "Customer updated successfully." });
        }

        // DELETE /api/customers/{id} → soft delete
        [HttpDelete, Route("{id:guid}")]
        public async Task<IHttpActionResult> DeleteCustomer(Guid id)
        {
            var customer = await _db.SalonCustomers.FirstOrDefaultAsync(c => c.CustomerId == id);
            if (customer == null) return NotFound();

            customer.Status = "Inactive";
            await _db.SaveChangesAsync();

            return StatusCode(HttpStatusCode.NoContent);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }

        // PUT /api/appointments/{id}
        [HttpPut, Route("{id:guid}")]
        public async Task<IHttpActionResult> UpdateAppointment(Guid id, [FromBody] AppointmentPatchDto dto)
        {
            if (dto == null) return BadRequest("Appointment data cannot be empty.");
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var appt = await _db.Appointments
                .Include(a => a.SalonCustomer)
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appt == null) return NotFound(); // Appointment not found

            // Update fields with the provided data, even if they were not changed
            appt.Status = !string.IsNullOrWhiteSpace(dto.Status) ? dto.Status.Trim() : appt.Status;
            appt.AppointmentType = !string.IsNullOrWhiteSpace(dto.AppointmentType) ? dto.AppointmentType.Trim() : appt.AppointmentType;

            if (dto.BookingDate.HasValue)
                appt.PreferredDate = dto.BookingDate.Value.Date;

            if (!string.IsNullOrWhiteSpace(dto.PreferredTime))
            {
                if (!TimeSpan.TryParse(dto.PreferredTime, out var t))
                    return BadRequest("PreferredTime must be HH:mm");
                appt.PreferredTime = t;
            }

            if (appt.SalonCustomer != null)
            {
                if (!string.IsNullOrWhiteSpace(dto.CustomerName))
                    appt.SalonCustomer.FullName = dto.CustomerName.Trim();

                if (!string.IsNullOrWhiteSpace(dto.CustomerPhone))
                    appt.SalonCustomer.PhoneNumber = dto.CustomerPhone.Trim();
            }

            // Save the updated appointment
            await _db.SaveChangesAsync();

            return Ok(new
            {
                AppointmentId = appt.AppointmentId,
                Status = appt.Status,
                AppointmentType = appt.AppointmentType
            });
        }

    }
}