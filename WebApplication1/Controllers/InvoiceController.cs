using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;
using System.Data.Entity;
using WebApplication1.Models.DTOs;
using System.Threading.Tasks;



namespace WebApplication1.Controllers
{
    [RoutePrefix("api/invoices")]
    public class InvoiceController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        // GET: api/invoices/services - Get all services for dropdown
        [HttpGet, Route("services")]
        public IHttpActionResult GetServices()
        {
            try
            {
                var services = db.Services
                    .Select(s => new
                    {
                        ServiceId = s.ServiceId,
                        ServiceName = s.ServiceName,
                        // Price = s.Price,
                        //  CategoryId = s.CategoryId,
                        //  CategoryName = s.Category != null ? s.Category.CategoryName : "",
                        SubServices = s.SubServices
                            .Select(ss => new
                            {
                                SubServiceId = ss.SubServiceId,
                                SubServiceName = ss.SubServiceName,
                                Price = ss.Price
                            }).ToList()
                    })
                    .ToList();

                return Ok(services);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // GET: api/invoices/customer/{phone} - Get customer details by phone
        [HttpGet, Route("customer/{phone}")]
        public IHttpActionResult GetCustomerByPhone(string phone)
        {
            try
            {
                var customer = db.PlatformCustomers
                    .Where(c => c.PhoneNumber == phone)
                    .Select(c => new
                    {
                        CustomerId = c.CustomerId,
                        FullName = c.FullName,
                        Phone = c.PhoneNumber,
                        Email = c.Email,
                        // Get recent appointments
                        Appointments = c.SalonCustomers
            .SelectMany(sc => sc.Appointments)
            .Where(a => a.Status == "Confirmed" || a.Status == "Completed")
            .OrderByDescending(a => a.BookingDate)
            .Take(5)
                            .Select(a => new
                            {
                                AppointmentId = a.AppointmentId,
                                AppointmentDate = a.BookingDate,
                                Status = a.Status,
                                Services = a.AppointmentServices.Select(aps => new
                                {
                                    AppointmentServiceId = aps.Id,
                                    ServiceId = aps.ServiceId,
                                    ServiceName = aps.Service.ServiceName,
                                    PriceAtBooking = aps.PriceAtBooking
                                }).ToList()
                            }).ToList()
                    })
                    .FirstOrDefault();

                if (customer == null)
                {
                    return NotFound();
                }

                return Ok(customer);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // GET: api/invoices/products - Get all products for invoice
        [HttpGet, Route("products")]
        public IHttpActionResult GetProducts()
        {
            try
            {
                var products = db.Products
                    .Select(p => new
                    {
                        ProductId = p.ProductId,
                        Name = p.Name,
                        Price = p.Price,
                        //  Category = p.Category == null ? "" : p.Category.CategoryName,
                        StockQuantity = p.ProductStocks.Sum(ps => ps.Quantity),
                        // GstRate = p.GstRate
                    })
                    .ToList();

                return Ok(products);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // GET: api/invoices/staff - Get all staff members
        [HttpGet, Route("staff")]
        public IHttpActionResult GetStaff()
        {
            try
            {
                var staff = db.Staffs
                    .Select(s => new
                    {
                        s.StaffId,
                        s.FullName,
                        s.Specializations
                    })
                    .ToList();

                return Ok(staff);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // GET: api/invoices/next-number - Get next invoice number
        [HttpGet, Route("next-number")]
        public IHttpActionResult GetNextInvoiceNumber()
        {
            try
            {
                var lastInvoiceCount = db.Invoices.Count();
                var nextNumber = lastInvoiceCount + 1;
                var invoiceNumber = $"INV-{nextNumber:D3}";

                return Ok(new { InvoiceNumber = invoiceNumber });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        [HttpPost, Route("")]
        public IHttpActionResult CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            // 1) Null check for incoming data
            if (dto == null) return BadRequest("Invalid payload.");

            // 2) Validate the ModelState
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // 3) Ensure AppointmentId is provided (PaymentMethod will be updated later)
            if (dto.AppointmentId == null)
            {
                return BadRequest("Missing AppointmentId");
            }
            Console.WriteLine($"AppointmentId: {dto.AppointmentId}");
            try
            {
                // ===== 0) Basic validations =====
                if (dto.CustomerId == Guid.Empty)
                    return BadRequest("CustomerId is required.");

                bool hasServices = dto.Services != null && dto.Services.Count > 0;
                bool hasProducts = dto.Products != null && dto.Products.Count > 0;
                if (!hasServices && !hasProducts)
                    return BadRequest("Please add at least one service or product.");

                // ===== 1) Resolve customer (accept PlatformCustomerId OR SalonCustomerId) =====
                PlatformCustomer platformCustomer = db.PlatformCustomers.Find(dto.CustomerId);
                SalonCustomer salonCustomer = null;

                Guid platformCustomerId = Guid.Empty;

                if (platformCustomer != null)
                {
                    platformCustomerId = platformCustomer.CustomerId;
                    salonCustomer = db.SalonCustomers
                        .FirstOrDefault(sc => sc.PlatformCustomerId == platformCustomerId);

                    if (salonCustomer == null)
                    {
                        salonCustomer = new SalonCustomer
                        {
                            CustomerId = Guid.NewGuid(),
                            PlatformCustomerId = platformCustomer.CustomerId,
                            FullName = platformCustomer.FullName,
                            PhoneNumber = platformCustomer.PhoneNumber,
                            CreatedAt = DateTime.Now
                        };
                        db.SalonCustomers.Add(salonCustomer);
                        db.SaveChanges();
                    }
                }
                else
                {
                    salonCustomer = db.SalonCustomers
                        .FirstOrDefault(sc => sc.CustomerId == dto.CustomerId);

                    if (salonCustomer == null)
                        return BadRequest("Invalid CustomerId.");

                    platformCustomerId = salonCustomer.PlatformCustomerId ?? Guid.Empty;
                }

                // ===== 2) Fetch Appointment Services for the AppointmentId =====
                var appointmentServices = db.AppointmentServices
                    .Where(s => s.AppointmentId == dto.AppointmentId)
                    .ToList();

                if (!appointmentServices.Any())
                {
                    return BadRequest("No services found for the provided AppointmentId.");
                }

                // ===== 3) Calculate totals =====
                decimal serviceSubtotal = appointmentServices.Sum(s => s.PriceAtBooking ?? 0m);
                decimal productSubtotal = dto.Products?.Sum(p => p.UnitPrice * p.Quantity) ?? 0m;
                decimal total = serviceSubtotal + productSubtotal;

                var DEFAULT_SALON_ID = Guid.Parse("00000000-0000-0000-0000-000000000021");
                var DEFAULT_BRANCH_ID = Guid.Parse("00000000-0000-0000-0000-000000000031");

                // ===== 4) Generate Invoice Number =====
                var lastInvoiceCount = db.Invoices.Count();
                var nextNumber = lastInvoiceCount + 1;
                var invoiceNumber = $"INV-{nextNumber:D3}"; // Generate the InvoiceNumber

                // ===== 5) Create invoice header =====
                var invoice = new Invoice
                {
                    InvoiceId = Guid.NewGuid(),
                    CustomerId = salonCustomer.CustomerId,
                    InvoiceDate = DateTime.Now,
                    Subtotal = total,
                    TotalAmount = total,
                    PaymentStatus = "Pending",
                    CreatedBy = dto.CreatedBy,
                    AppointmentId = dto.AppointmentId,
                    PaymentMethod = dto.PaymentMethod,  // Ensure this is set properly
                    Notes = dto.Notes,
                    SalonId = DEFAULT_SALON_ID,
                    BranchId = DEFAULT_BRANCH_ID,
                    InvoiceNumber = invoiceNumber // Set the InvoiceNumber dynamically here
                };

                db.Invoices.Add(invoice);
                db.SaveChanges();  // Save the invoice to the database

                // Start a transaction for adding services and products
                //using (var tx = db.Database.BeginTransaction())
                //{
                //    try
                //    {
                //        // ===== 6) Add Services to Invoice =====
                //        foreach (var service in appointmentServices)
                //        {
                //            var dtoSvc = dto.Services?
                //                .FirstOrDefault(s =>
                //                    (s.AppointmentServiceId == service.Id) ||
                //                    (s.ServiceId == service.ServiceId && s.SubServiceId == service.SubServiceId)
                //                );

                //            var invoiceService = new InvoiceService
                //            {
                //                InvoiceId = invoice.InvoiceId,
                //                AppointmentServiceId = service.Id,
                //                StaffId = service.AssignedStaffId ?? Guid.Empty,
                //                PriceAtBooking = service.PriceAtBooking ?? 0,
                //                GstRatePercent = dtoSvc?.GstRatePercent ?? 0,
                //                QuickAddServices = Convert.ToInt32(dtoSvc?.QuickAddServices ?? "0")
                //            };

                //            db.InvoiceServices.Add(invoiceService);
                //        }


                // ===== 6) Add Services and Products to Invoice =====
                using (var tx = db.Database.BeginTransaction())
                {
                    try
                    {
                        if (dto.Services != null && dto.Services.Any())
                        {
                            int lastValidAppointmentServiceId = 0;

                            foreach (var s in dto.Services)
                            {
                                var matchingAppService = appointmentServices
                                    .FirstOrDefault(a =>
                                        a.ServiceId == s.ServiceId &&
                                        a.SubServiceId == s.SubServiceId);

                                if (matchingAppService == null)
                                {
                                    matchingAppService = appointmentServices
                                        .FirstOrDefault(a => a.ServiceId == s.ServiceId);
                                }

                                int appointmentServiceId = 0;

                                if (matchingAppService != null)
                                {
                                    appointmentServiceId = matchingAppService.Id;
                                    lastValidAppointmentServiceId = matchingAppService.Id;
                                }
                                else if (lastValidAppointmentServiceId != 0)
                                {
                                    appointmentServiceId = lastValidAppointmentServiceId;
                                }

                                Guid staffId = s.StaffId != Guid.Empty
                                    ? s.StaffId
                                    : (matchingAppService?.AssignedStaffId ?? Guid.Empty);

                                var invoiceService = new InvoiceService
                                {
                                    InvoiceId = invoice.InvoiceId,
                                    AppointmentServiceId = appointmentServiceId,
                                    StaffId = staffId,
                                    PriceAtBooking = s.PriceAtBooking,
                                    GstRatePercent = s.GstRatePercent,
                                    QuickAddServices = s.SubServiceId ?? 0
                                };

                                db.InvoiceServices.Add(invoiceService);
                            }
                        }

                        // ===== 7) Add Products to Invoice =====
                        if (dto.Products != null)
                        {
                            foreach (var product in dto.Products)
                            {
                                // Check if ProductStaffId is provided, otherwise, leave it as null
                                var productStaffId = product.ProductStaffId.HasValue ? product.ProductStaffId.Value : (Guid?)null;

                                var invoiceProduct = new InvoiceProduct
                                {
                                    InvoiceId = invoice.InvoiceId,
                                    ProductId = product.ProductId,
                                    ProductStaffId = productStaffId, // <- HERE
                                    Quantity = product.Quantity,
                                    UnitPrice = product.UnitPrice,
                                    GstRatePercent = product.GstRatePercent
                                };

                                db.InvoiceProducts.Add(invoiceProduct);

                            }

                        }


                        db.SaveChanges();  // Save services and products to the database

                        // Commit the transaction after all changes are made
                        tx.Commit();

                        return Ok(new { InvoiceId = invoice.InvoiceId, InvoiceNumber = invoice.InvoiceNumber, Status = "Invoice saved" });

                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();  // Rollback the transaction in case of an error
                        return InternalServerError(ex);
                    }
                }
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // PATCH: /api/invoices/{invoiceId}/update-payment-status
        [HttpPatch, Route("{invoiceId:guid}/update-payment-status")]
        public IHttpActionResult UpdatePaymentStatus(Guid invoiceId, [FromBody] UpdatePaymentStatusDto body)
        {
            try
            {
                if (body == null || string.IsNullOrWhiteSpace(body.PaymentStatus))
                    return BadRequest("PaymentStatus is required.");

                var invoice = db.Invoices.Find(invoiceId);
                if (invoice == null) return NotFound();

                invoice.PaymentStatus = body.PaymentStatus; // e.g., "Completed"
                db.SaveChanges();

                return Ok(new { invoice.InvoiceId, invoice.InvoiceNumber, invoice.PaymentStatus });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        [HttpPatch, Route("{invoiceId:guid}/update-payment-method")]

        public IHttpActionResult UpdatePaymentMethod(Guid invoiceId, [FromBody] UpdatePaymentMethodDto body)
        {
            try
            {
                var invoice = db.Invoices.Find(invoiceId);
                if (invoice == null) return NotFound();

                invoice.PaymentMethod = body?.PaymentMethod; // Get value from the DTO
                db.SaveChanges();

                return Ok(new { invoice.InvoiceId, invoice.InvoiceNumber, invoice.PaymentMethod });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        // GET: api/invoices - Get all invoices for previous invoices page
        [HttpGet, Route("")]
        public IHttpActionResult GetAllInvoices()
        {
            try
            {
                var invoices = db.Invoices
                    .OrderByDescending(i => i.InvoiceDate)
                    .Select(i => new
                    {
                        InvoiceId = i.InvoiceId,
                        InvoiceNumber = i.InvoiceNumber,
                        InvoiceDate = i.InvoiceDate,
                        CustomerName = i.SalonCustomer.FullName,
                        CustomerPhone = i.SalonCustomer.PhoneNumber,
                        TotalAmount = i.TotalAmount,
                        Notes = i.Notes,
                        PaymentStatus = i.PaymentStatus,

                        // FINAL FIX: This query uses JOINs to correctly find the service names.
                        Services = (from invSvc in i.InvoiceServices
                                    join appSvc in db.AppointmentServices on invSvc.AppointmentServiceId equals appSvc.Id
                                    join svc in db.Services on appSvc.ServiceId equals svc.ServiceId
                                    select svc.ServiceName).ToList()
                    })
                    .ToList();

                return Ok(invoices);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        // GET: api/invoices/{id}
        [HttpGet, Route("{id:guid}")]
        public IHttpActionResult GetInvoice(Guid id)
        {
            try
            {
                var inv = db.Invoices.Find(id);
                if (inv == null) return NotFound();

                var details = new InvoiceDetailsDto
                {
                    InvoiceId = inv.InvoiceId,
                    InvoiceNumber = inv.InvoiceNumber,
                    InvoiceDate = inv.InvoiceDate ?? DateTime.Now,            // safe
                    SubTotal = inv.Subtotal ?? 0m,                       // safe
                    Discount = inv.Discount ?? 0m,                       // safe
                    TaxAmount = inv.TaxAmount ?? 0m,                       // safe
                    TotalAmount = inv.TotalAmount ?? ((inv.Subtotal ?? 0m) + (inv.TaxAmount ?? 0m) - (inv.Discount ?? 0m)),
                    Notes = inv.Notes,

                    ServiceLines = (from i in db.InvoiceServices
                                    join a in db.AppointmentServices on i.AppointmentServiceId equals a.Id
                                    join svc in db.Services on a.ServiceId equals svc.ServiceId
                                    where i.InvoiceId == inv.InvoiceId
                                    select new InvoiceServiceLineDto
                                    {
                                        AppointmentServiceId = i.AppointmentServiceId,
                                        ServiceName = svc.ServiceName,
                                        StaffId = i.StaffId,
                                        PriceAtBooking = i.PriceAtBooking,     // decimal? is fine in DTO
                                        GstRatePercent = i.GstRatePercent      // decimal? ok if column nullable
                                    }).ToList(),

                    ProductLines = (from ip in db.InvoiceProducts
                                    join p in db.Products on ip.ProductId equals p.ProductId
                                    where ip.InvoiceId == inv.InvoiceId
                                    select new InvoiceProductLineDto
                                    {
                                        ProductId = p.ProductId,
                                        ProductName = p.Name,
                                        ProductStaffId = ip.ProductStaffId,
                                        Quantity = ip.Quantity,
                                        UnitPrice = ip.UnitPrice,
                                        GstRatePercent = ip.GstRatePercent
                                    }).ToList()
                };

                return Ok(details);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        // GET: api/invoices/invoice-details/{invoiceId}
        [HttpGet, Route("invoice-details/{invoiceId:guid}")]
        public async Task<IHttpActionResult> GetInvoiceDetails(Guid invoiceId)
        {
            try
            {
                // Fetch the invoice with related data
                var invoice = await db.Invoices
                    .Where(i => i.InvoiceId == invoiceId)
                    .Include(i => i.SalonCustomer)  // Ensure SalonCustomer is included
                    .Include(i => i.InvoiceServices.Select(s => s.AppointmentService.Service))  // Ensure services are included
                    .Include(i => i.InvoiceProducts.Select(p => p.Product))  // Ensure products are included
                    .FirstOrDefaultAsync();

                // Check if invoice exists
                if (invoice == null)
                {
                    Console.WriteLine($"Invoice not found for ID: {invoiceId}");
                    return NotFound();  // Return 404 if invoice is not found
                }

                // Calculate subtotals
                decimal servicesSubtotal = invoice.InvoiceServices.Sum(s => s.PriceAtBooking);
                decimal productsSubtotal = invoice.InvoiceProducts.Sum(p => p.UnitPrice * p.Quantity);
                decimal totalAmount = servicesSubtotal + productsSubtotal;

                // Prepare the response data
                var invoiceDetails = new
                {
                    InvoiceId = invoice.InvoiceId,
                    InvoiceDate = invoice.InvoiceDate?.ToString("yyyy-MM-dd"),
                    InvoiceNumber = invoice.InvoiceNumber,
                    CustomerName = invoice.SalonCustomer.FullName,
                    CustomerPhone = invoice.SalonCustomer.PhoneNumber,
                    PaymentMethod = invoice.PaymentMethod ?? "Not Selected",

                    // For Invoice Services
                    Services = invoice.InvoiceServices.Select(s => new
                    {
                        ServiceName = s.AppointmentService.Service.ServiceName,
                        PriceAtBooking = s.PriceAtBooking,
                        ServiceType = "Appointment" // Label as Appointment Service
                    }).ToList(),

                    // For Quick Add Services (you need to fetch these as well)
                    QuickAddServices = invoice.InvoiceServices.Select(s => new
                    {
                        ServiceName = s.AppointmentService.Service.ServiceName, // Assuming the correct name is fetched here
                        PriceAtBooking = s.PriceAtBooking,
                        ServiceType = "Quick Add" // Label as Quick Add Service
                    }).ToList(),

                    Products = invoice.InvoiceProducts.Select(p => new
                    {
                        ProductName = p.Product.Name,
                        UnitPrice = p.UnitPrice,
                        Quantity = p.Quantity
                    }).ToList(),

                    ServicesSubtotal = servicesSubtotal,
                    ProductsSubtotal = productsSubtotal,
                    TotalAmount = totalAmount
                };

                return Ok(invoiceDetails);  // Return the invoice details
            }
            catch (Exception ex)
            {
                // Log the error message
                Console.WriteLine($"Error fetching invoice details: {ex.Message}");
                return InternalServerError(ex);  // Return 500 in case of an error
            }
        }


        [HttpGet, Route("customer-by-appointment/{appointmentId:guid}")]
        public IHttpActionResult GetCustomerByAppointmentId(Guid appointmentId)
        {
            try
            {
                // Query to get customer details for the given AppointmentId
                var customerDetails = db.Appointments
                    .Where(a => a.AppointmentId == appointmentId)
                    .Join(db.SalonCustomers, a => a.CustomerId, sc => sc.CustomerId, (a, sc) => new { a, sc })
                    .Join(db.PlatformCustomers, combined => combined.a.CustomerId, pc => pc.CustomerId,
                        (combined, pc) => new {
                            CustomerName = combined.sc.FullName ?? pc.FullName,
                            CustomerPhone = combined.sc.PhoneNumber ?? pc.PhoneNumber
                        })
                    .FirstOrDefault();

                if (customerDetails == null)
                {
                    return NotFound();  // If no customer is found
                }

                return Ok(customerDetails);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        // GET: api/invoices/staff/{staffId}
        [HttpGet, Route("staff/{staffId:guid}")]
        public IHttpActionResult GetStaffById(Guid staffId)
        {
            try
            {
                var staff = db.Staffs
                    .Where(s => s.StaffId == staffId)
                    .Select(s => new { s.StaffId, s.FullName })
                    .FirstOrDefault();

                if (staff == null)
                {
                    return NotFound();
                }

                return Ok(staff);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}