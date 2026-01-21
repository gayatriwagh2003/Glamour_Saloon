using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.DTOs;
using System.Data.Entity;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/custappointments")]
    public class BookAppointmentController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        #region Create Appointment (Customer Side)
        [HttpPost]
        [Route("book")]
        public async Task<IHttpActionResult> BookAppointment(AppointmentBookingDto dto)
        {
            if (dto == null)
                return BadRequest("Appointment data is missing.");

            if (dto.CustomerId == Guid.Empty)
                return BadRequest("Invalid CustomerId.");

            if (dto.SelectedServices == null || !dto.SelectedServices.Any())
                return BadRequest("At least one service must be selected.");

            if (dto.FullAmount <= 0)
                return BadRequest("FullAmount must be greater than zero.");

            if (string.IsNullOrWhiteSpace(dto.PreferredTime))
                return BadRequest("PreferredTime is required.");

            if (!TimeSpan.TryParse(dto.PreferredTime, out TimeSpan preferredTime))
                return BadRequest("Invalid PreferredTime format. Use HH:mm or HH:mm:ss.");

            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    Guid platformCustomerId = (Guid)dto.CustomerId;
                    Guid currentSalonId = new Guid("00000000-0000-0000-0000-000000000021");  // Or fetch from session/token
                    Guid currentBranchId = dto.BranchId;

                    // Check if SalonCustomer exists
                    var salonCustomer = db.SalonCustomers
                        .FirstOrDefault(c => c.PlatformCustomerId == platformCustomerId && c.BranchId == currentBranchId);

                    if (salonCustomer == null)
                    {
                        // Fetch PlatformCustomer
                        var platformCustomer = db.PlatformCustomers.FirstOrDefault(pc => pc.CustomerId == platformCustomerId);
                        if (platformCustomer == null)
                            return BadRequest("Platform customer not found.");

                        // Create new SalonCustomer
                        salonCustomer = new SalonCustomer
                        {
                            CustomerId = Guid.NewGuid(),
                            PlatformCustomerId = platformCustomer.CustomerId,
                            FullName = platformCustomer.FullName,
                            PhoneNumber = platformCustomer.PhoneNumber,
                            SalonId = currentSalonId,
                            BranchId = currentBranchId,
                            CreatedAt = DateTime.UtcNow,
                            Status = "Active",
                            IsMember = false,
                            LoyaltyPoints = 0
                        };

                        db.SalonCustomers.Add(salonCustomer);
                        await db.SaveChangesAsync();
                    }

                    // Create Appointment
                    var appointment = new Appointment
                    {
                        AppointmentId = Guid.NewGuid(),
                        CustomerId = salonCustomer.CustomerId,  // ✅ Use SalonCustomer's ID
                        SalonId = salonCustomer.SalonId,
                        BranchId = dto.BranchId,
                        BookingDate = DateTime.UtcNow,
                        PreferredDate = dto.BookingDate.Date,
                        PreferredTime = preferredTime,
                        FullAmount = dto.FullAmount,
                        Status = dto.Status ?? "Pending"
                    };

                    db.Appointments.Add(appointment);

                    // Add Appointment Services and Subservices
                    foreach (var service in dto.SelectedServices)
                    {
                        var serviceExists = db.Services.Any(s => s.ServiceId == service.ServiceId);
                        if (!serviceExists)
                            return BadRequest($"Service {service.ServiceId} does not exist.");

                        var subServiceExists = db.SubServices.Any(ss => ss.SubServiceId == service.SubServiceId);


                        if (!subServiceExists)
                            return BadRequest($"SubServiceId {service.SubServiceId} does not exist.");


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

                    return Ok(new { AppointmentId = appointment.AppointmentId, Status = appointment.Status });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine("Inner Exception: " + ex.InnerException.Message);

                return InternalServerError(new Exception($"An error occurred while booking the appointment: {ex.Message}"));
            }
        }
        #endregion
        #region Get All Services
        [HttpGet]
        [Route("services")]
        public IHttpActionResult GetAllServices()
        {
            var services = db.Services
                             .Select(s => new
                             {
                                 s.ServiceId,
                                 s.ServiceName,
                                 s.Description,
                                // Price = s.Price ?? 0  // Assuming that Price is a nullable field
                             })
                             .ToList();

            if (!services.Any())
                return NotFound();

            return Ok(services);
        }
        #endregion
        #region Get SubServices By Service
        [HttpGet]
        [Route("subservices/{serviceId:guid}")]
        public IHttpActionResult GetSubServicesByService(Guid serviceId)
        {
            var subServices = db.SubServices
                                .Where(s => s.ServiceId == serviceId)
                                .Select(s => new
                                {
                                    s.SubServiceId,
                                    s.SubServiceName,
                                    s.Price,
                                    s.Description
                                })
                                .ToList();

            if (!subServices.Any())
                return NotFound();

            return Ok(subServices);
        }
        #endregion

        #region Get Appointment By ID (Customer Side)
        [HttpGet]
        [Route("{id:guid}")]
        public async Task<IHttpActionResult> GetAppointmentById(Guid id)
        {
            var appointment = await db.Appointments
                .Include(a => a.SalonCustomer)
                .Include(a => a.AppointmentServices.Select(s => s.Service))
                .Include(a => a.AppointmentServices.Select(s => s.Staff))
                .SingleOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
                return NotFound();

            return Ok(new
            {
                appointment.AppointmentId,
                CustomerName = appointment.SalonCustomer?.FullName,
                AppointmentDate = appointment.PreferredDate,
                StartTime = appointment.PreferredTime.ToString(),
                Status = appointment.Status,
                Services = appointment.AppointmentServices.Select(s => new
                {
                    ServiceName = s.Service?.ServiceName,
                    PriceAtBooking = s.PriceAtBooking,
                    EstimatedDurationMins = s.EstimatedDurationMins
                }).ToList()
            });
        }
        #endregion

        #region Get Appointments For Customer
        [HttpGet]
        [Route("customer/{customerId:guid}")]
        public IHttpActionResult GetAppointmentsForCustomer(Guid customerId)
        {
            var appointments = db.Appointments
                .Where(a => a.CustomerId == customerId)
                .Include(a => a.AppointmentServices.Select(s => s.Service))
                .ToList();

            if (!appointments.Any())
                return NotFound();

            return Ok(appointments.Select(a => new
            {
                a.AppointmentId,
                a.PreferredDate,
                a.PreferredTime,
                a.Status,
                Services = a.AppointmentServices.Select(s => new
                {
                    ServiceName = s.Service?.ServiceName,
                    PriceAtBooking = s.PriceAtBooking
                }).ToList()
            }));
        }
        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}
