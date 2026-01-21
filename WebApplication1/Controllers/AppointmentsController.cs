using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Http;
using System.Data.Entity;
using WebApplication1.Models;
using WebApplication1.Models.DTOs;
using System.Globalization;



namespace WebApplication1.Controllers
{
    [RoutePrefix("api/appointments")]
    public class AppointmentsController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        #region Create Appointment
        [HttpPost, Route("")]
        public async Task<IHttpActionResult> CreateAppointment(AppointmentBookingDto dto)
        {
            if (dto == null || dto.SelectedServices == null || !dto.SelectedServices.Any())
                return BadRequest("Invalid appointment data or no services selected.");

            Guid currentSaloonId = new Guid("00000000-0000-0000-0000-000000000021");
            Guid currentBranchId = new Guid("00000000-0000-0000-0000-000000000031");

            if (dto.BookingDate == default(DateTime))
                return BadRequest("BookingDate is required.");

            if (!TimeSpan.TryParse(dto.PreferredTime ?? "", out var prefTime))
                return BadRequest("Invalid PreferredTime (use HH:mm).");

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var customer = new SalonCustomer
                    {
                        CustomerId = Guid.NewGuid(),
                        FullName = dto.CustomerName ?? "Walk-in Customer",
                        PhoneNumber = dto.CustomerPhone ?? "0000000000",
                        SalonId = currentSaloonId,
                        BranchId = currentBranchId
                    };
                    db.SalonCustomers.Add(customer);
                    await db.SaveChangesAsync();

                    var appointment = new Appointment
                    {
                        AppointmentId = Guid.NewGuid(),
                        CustomerId = customer.CustomerId,
                        SalonId = currentSaloonId,
                        BranchId = currentBranchId,
                        BookingDate = DateTime.UtcNow,
                        PreferredDate = dto.BookingDate.Date,
                        PreferredTime = prefTime,
                        FullAmount = dto.FullAmount,
                        AdvancePaid = dto.TokenAmount ?? 0,
                        Status = dto.Status ?? "Pending"
                    };
                    db.Appointments.Add(appointment);

                    foreach (var service in dto.SelectedServices)
                    {
                        db.AppointmentServices.Add(new AppointmentService
                        {
                            AppointmentId = appointment.AppointmentId,
                            ServiceId = service.ServiceId,
                            SubServiceId = service.SubServiceId,
                            AssignedStaffId = service.AssignedStaffId,
                            PriceAtBooking = service.Price,
                            EstimatedDurationMins = service.DurationMins
                        });
                    }

                    await db.SaveChangesAsync();
                    transaction.Commit();

                    return Ok(new { AppointmentId = appointment.AppointmentId });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    var detailedError = ex.InnerException?.InnerException?.Message
                                        ?? ex.InnerException?.Message
                                        ?? ex.Message;

                    return InternalServerError(new Exception($"CreateAppointment failed: {detailedError}"));
                }
            }
        }
        #endregion

        #region Get Appointment By ID
        [HttpGet, Route("{id:guid}", Name = "GetAppointmentById")]
        public async Task<IHttpActionResult> GetAppointmentById(Guid id)
        {
            var appointment = await db.Appointments
                .Include(a => a.SalonCustomer)
                .Include(a => a.AppointmentServices.Select(s => s.Service))
                .Include(a => a.AppointmentServices.Select(s => s.SubService)) // <-- add this
                .Include(a => a.AppointmentServices.Select(s => s.Staff))
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
                return NotFound();

            // collect unique line-level staff
            var lineStaffIds = appointment.AppointmentServices
                .Select(s => s.AssignedStaffId)
                .Where(idv => idv.HasValue)
                .Select(idv => idv.Value)
                .Distinct()
                .ToList();

            Guid? primaryStaffId = null;
            string primaryStaffName = null;

            if (lineStaffIds.Count == 1)
            {
                primaryStaffId = lineStaffIds[0];
                primaryStaffName = appointment.AppointmentServices
                    .Where(s => s.AssignedStaffId == primaryStaffId && s.Staff != null)
                    .Select(s => s.Staff.FullName)
                    .FirstOrDefault();
            }

            // NOTE: yahan anonymous object return kar rahe hain taaki DTO files change na karni pade.
            // Agar aap DTOs extend karna chahen to same fields wahan add kar dijiye.
            return Ok(new
            {
                AppointmentId = appointment.AppointmentId,
                CustomerId = appointment.CustomerId,
                CustomerName = appointment.SalonCustomer?.FullName,
                CustomerPhone = appointment.SalonCustomer?.PhoneNumber,

                AppointmentDate = appointment.PreferredDate ?? DateTime.MinValue,
                StartTime = appointment.PreferredTime?.ToString(@"hh\:mm"),
                Status = appointment.Status,

                // convenience for dropdown preselect
                PrimaryAssignedStaffId = primaryStaffId,
                PrimaryAssignedStaffName = primaryStaffName,

                // backward-compat (optional)
                StylistName = appointment.AppointmentServices.Where(s => s.Staff != null).Select(s => s.Staff.FullName).FirstOrDefault(),
                ServiceName = appointment.AppointmentServices.Select(s => s.Service.ServiceName).FirstOrDefault(),
                AssignedStaffName = appointment.AppointmentServices.Where(s => s.Staff != null).Select(s => s.Staff.FullName).FirstOrDefault(),

                // per-line details: yahi invoice.js pick karega (AssignedStaffId + StaffName)
                Services = appointment.AppointmentServices.Select(s => new
                {

                    ServiceId = s.ServiceId,
                    SubServiceId = s.SubServiceId,


                    ServiceName = s.Service?.ServiceName,
                    SubServiceName = s.SubService?.SubServiceName,


                    AssignedStaffId = s.AssignedStaffId,
                    StaffName = s.Staff?.FullName,

                    PriceAtBooking = (decimal)(s.PriceAtBooking ?? 0),
                    EstimatedDurationMins = (int)(s.EstimatedDurationMins ?? 60)
                }).ToList()
            });
        }

        #endregion

        #region Get Appointments By Date with Filters
        [HttpGet, Route("day")]
        public async Task<IHttpActionResult> GetAppointmentsForDate(
            [FromUri] DateTime date,
            [FromUri] string type = null,
            [FromUri] string stylist = null,
            [FromUri] string service = null)
        {
            var day = date.Date;

            var appointments = db.Appointments
                .Where(a => DbFunctions.TruncateTime(a.PreferredDate) == day)
                .Include(a => a.SalonCustomer)
                .Include(a => a.AppointmentServices.Select(s => s.Service))
                .Include(a => a.AppointmentServices.Select(s => s.Staff));

            if (!string.IsNullOrEmpty(type))
            {
                if (type.Equals("walk-in", StringComparison.OrdinalIgnoreCase))
                {
                    appointments = appointments.Where(a => (a.Status ?? "").ToLower().Contains("walk"));
                }
                else if (type.Equals("online", StringComparison.OrdinalIgnoreCase))
                {
                    appointments = appointments.Where(a => !(a.Status ?? "").ToLower().Contains("walk"));
                }
            }

            if (!string.IsNullOrEmpty(stylist) && Guid.TryParse(stylist, out Guid stylistId))
            {
                appointments = appointments.Where(a => a.AppointmentServices.Any(s => s.AssignedStaffId == stylistId));
            }

            if (!string.IsNullOrEmpty(service) && Guid.TryParse(service, out Guid serviceId))
            {
                appointments = appointments.Where(a => a.AppointmentServices.Any(s => s.ServiceId == serviceId));
            }

            var list = await appointments.ToListAsync();

            var shaped = list.Select(a =>
            {
                var durMins = a.AppointmentServices
                    .Select(s => (int?)s.EstimatedDurationMins)
                    .Where(m => m.HasValue)
                    .DefaultIfEmpty(60)
                    .Sum() ?? 60;

                var staffNames = string.Join(", ",
                    a.AppointmentServices
                        .Where(s => s.Staff != null)
                        .Select(s => s.Staff.FullName)
                        .Distinct());

                return new
                {
                    AppointmentId = a.AppointmentId,
                    CustomerName = a.SalonCustomer?.FullName,
                    CustomerPhone = a.SalonCustomer?.PhoneNumber,
                    Status = a.Status,
                    ServiceName = a.AppointmentServices.FirstOrDefault()?.Service?.ServiceName ?? "N/A",
                    StartTime = a.PreferredTime?.ToString(@"hh\:mm"), // ✅ fixed
                    DurationMins = durMins,
                    StaffNames = staffNames,
                    Type = ((a.Status ?? "").IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0) ? "Walk-in" : "Walk-in"
                };
            });

            return Ok(shaped);
        }
        #endregion

        #region Complete
        [HttpPatch, Route("{id:guid}/complete")]
        public async Task<IHttpActionResult> CompleteAppointment(Guid id)
        {
            var appt = await db.Appointments
                .Include(a => a.AppointmentServices)
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appt == null) return NotFound();

            if (!appt.PreferredDate.HasValue || !appt.PreferredTime.HasValue)
                return Content(HttpStatusCode.BadRequest, "Appointment has no scheduled date/time.");

            var start = appt.PreferredDate.Value.Date.Add(appt.PreferredTime.Value);

            var durationMins = appt.AppointmentServices
                                   .Select(s => (int?)s.EstimatedDurationMins)
                                   .Where(m => m.HasValue)
                                   .DefaultIfEmpty(60)
                                   .Sum() ?? 60;

            var end = start.AddMinutes(durationMins);
            var now = DateTime.Now;

            if (!(now >= start && now <= end))
                return Content(HttpStatusCode.Conflict, "Only ongoing appointments can be completed.");

            if (string.Equals(appt.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                return Ok(new { message = "Already completed.", AppointmentId = appt.AppointmentId, Status = appt.Status });

            appt.Status = "Completed";
            await db.SaveChangesAsync();

            return Ok(new { AppointmentId = appt.AppointmentId, Status = appt.Status });
        }
        #endregion

        #region Delete
        [HttpDelete, Route("{id:guid}")]
        public async Task<IHttpActionResult> DeleteAppointment(Guid id)
        {
            var appt = await db.Appointments
                .Include(a => a.AppointmentServices)
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appt == null) return NotFound();

            if (appt.AppointmentServices.Any())
                db.AppointmentServices.RemoveRange(appt.AppointmentServices);

            db.Appointments.Remove(appt);
            await db.SaveChangesAsync();

            return StatusCode(HttpStatusCode.NoContent);
        }
        #endregion

        #region Services / Staff / Subservices
        [HttpGet, Route("services")]
        public IHttpActionResult GetServices()
        {
            var services = db.Services
                .Select(s => new
                {
                    serviceId = s.ServiceId,
                    serviceName = s.ServiceName
                }).ToList();

            return Ok(services);
        }

        [HttpGet, Route("assigned-staff")]
        public IHttpActionResult GetAssignedStaff()
        {
            var staffList = db.Staffs
                .Select(s => new
                {
                    staffId = s.StaffId,
                    name = s.FullName
                }).ToList();

            return Ok(staffList);
        }

        [HttpGet, Route("byservice/{serviceId:guid}")]
        public IHttpActionResult GetSubservicesByService(Guid serviceId)
        {
            var subservices = db.SubServices
                .Where(s => s.ServiceId == serviceId)
                .Select(s => new
                {
                    SubServiceId = s.SubServiceId,
                    SubServiceName = s.SubServiceName,
                    Price = s.Price,
                    Description = s.Description
                }).ToList();

            if (!subservices.Any())
                return NotFound();

            return Ok(subservices);
        }

        #endregion

        #region Update Appointment
        [HttpPut, Route("{id:guid}")]
        public async Task<IHttpActionResult> UpdateAppointment(Guid id, AppointmentBookingDto dto)
        {
            if (dto == null) return BadRequest("Appointment data is required.");
            if (dto.BookingDate == default(DateTime)) return BadRequest("BookingDate is required.");
            if (!TimeSpan.TryParse(dto.PreferredTime ?? "", out var prefTime))
                return BadRequest("Invalid PreferredTime (use HH:mm).");

            var appointment = await db.Appointments
                .Include(a => a.AppointmentServices)
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null) return NotFound();

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    appointment.PreferredDate = dto.BookingDate.Date;
                    appointment.PreferredTime = prefTime;
                    appointment.FullAmount = dto.FullAmount;
                    appointment.AdvancePaid = dto.TokenAmount ?? appointment.AdvancePaid;
                    appointment.Status = dto.Status ?? appointment.Status;

                    var customer = await db.SalonCustomers
                        .SingleOrDefaultAsync(c => c.CustomerId == appointment.CustomerId);
                    if (customer != null)
                    {
                        if (!string.IsNullOrEmpty(dto.CustomerName))
                            customer.FullName = dto.CustomerName;
                        if (!string.IsNullOrEmpty(dto.CustomerPhone))
                            customer.PhoneNumber = dto.CustomerPhone;
                    }

                    if (appointment.AppointmentServices.Any())
                        db.AppointmentServices.RemoveRange(appointment.AppointmentServices);

                    if (dto.SelectedServices != null && dto.SelectedServices.Any())
                    {
                        foreach (var service in dto.SelectedServices)
                        {
                            db.AppointmentServices.Add(new AppointmentService
                            {
                                AppointmentId = appointment.AppointmentId,
                                ServiceId = service.ServiceId,
                                SubServiceId = service.SubServiceId,
                                AssignedStaffId = service.AssignedStaffId,
                                PriceAtBooking = service.Price,
                                EstimatedDurationMins = service.DurationMins
                            });
                        }
                    }

                    await db.SaveChangesAsync();
                    transaction.Commit();

                    return Ok(new { AppointmentId = appointment.AppointmentId, Message = "Appointment updated successfully." });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    var detailedError = ex.InnerException?.InnerException?.Message
                                        ?? ex.InnerException?.Message
                                        ?? ex.Message;

                    return InternalServerError(new Exception($"UpdateAppointment failed: {detailedError}"));
                }
            }
        }
        #endregion

        #region Reschedule
        [HttpPut, Route("{id:guid}/reschedule")]
        public async Task<IHttpActionResult> RescheduleAppointment(Guid id, RescheduleDto dto)
        {
            if (dto == null) return BadRequest("New date/time are required.");
            if (dto.BookingDate == default(DateTime)) return BadRequest("BookingDate is required.");

            // Parse time (supports HH:mm / H:mm / HH:mm:ss / H:mm:ss)
            var timeStr = (dto.PreferredTime ?? string.Empty).Trim();
            TimeSpan newTime;
            var fmts = new[] { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"h\:mm\:ss" };
            if (!TimeSpan.TryParseExact(timeStr, fmts, CultureInfo.InvariantCulture, out newTime)
                && !TimeSpan.TryParse(timeStr, out newTime))
            {
                return BadRequest("Invalid PreferredTime (use HH:mm or HH:mm:ss).");
            }

            var appt = await db.Appointments
                .Include(a => a.SalonCustomer)
                .Include(a => a.AppointmentServices)
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appt == null) return NotFound();

            // apply date/time
            appt.PreferredDate = dto.BookingDate.Date;
            appt.PreferredTime = newTime;

            // ✅ ADD THIS HERE before you rebuild services
            Guid? fallbackStaffId = appt.AppointmentServices
                .Where(s => s.AssignedStaffId.HasValue)
                .Select(s => s.AssignedStaffId.Value)
                .FirstOrDefault();

            Guid? staffToUse = dto.AssignedStaffId ?? fallbackStaffId;

            // optional: update customer info if supplied
            if (appt.SalonCustomer != null)
            {
                if (!string.IsNullOrWhiteSpace(dto.FullName))
                    appt.SalonCustomer.FullName = dto.FullName.Trim();
                if (!string.IsNullOrWhiteSpace(dto.PhoneNumber))
                    appt.SalonCustomer.PhoneNumber = dto.PhoneNumber.Trim();
            }

            // update staff on each line if provided
            if (dto.AssignedStaffId.HasValue && appt.AppointmentServices.Any())
            {
                foreach (var svc in appt.AppointmentServices)
                    svc.AssignedStaffId = dto.AssignedStaffId.Value;
            }


            // change services if provided:
            // strategy: clear old lines, add new lines for provided ServiceIds
            // change services if provided:
            // change services if provided:
            if (dto.ServiceIds != null && dto.ServiceIds.Any())
            {
                if (appt.AppointmentServices.Any())
                    db.AppointmentServices.RemoveRange(appt.AppointmentServices);

                foreach (var sid in dto.ServiceIds)
                {
                    var sub = await db.SubServices
                                      .Where(x => x.ServiceId == sid)
                                      .OrderBy(x => x.SubServiceName)
                                      .FirstOrDefaultAsync();

                    if (sub == null)
                        return BadRequest("Selected service has no subservices configured.");

                    // non-nullable decimal price; no ??
                    decimal price = sub.Price;
                    int durationMins = 60; // or map your real column if you have one

                    db.AppointmentServices.Add(new AppointmentService
                    {
                        AppointmentId = appt.AppointmentId,
                        ServiceId = sid,
                        SubServiceId = sub.SubServiceId,
                        AssignedStaffId = staffToUse,        // ✅ keep or apply staff
                        PriceAtBooking = price,
                        EstimatedDurationMins = durationMins
                    });
                }
            }




            await db.SaveChangesAsync();

            return Ok(new
            {
                AppointmentId = appt.AppointmentId,
                AppointmentDate = appt.PreferredDate?.ToString("yyyy-MM-dd"),
                StartTime = appt.PreferredTime?.ToString(@"hh\:mm"),
                CustomerName = appt.SalonCustomer?.FullName,
                CustomerPhone = appt.SalonCustomer?.PhoneNumber,
                Message = "Rescheduled successfully."
            });
        }


        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}