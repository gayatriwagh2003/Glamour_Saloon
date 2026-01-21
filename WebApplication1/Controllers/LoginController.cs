using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Web.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.Configuration;
using System.Data.Entity.Validation;
using System.Data.Entity.Infrastructure;
using WebApplication1.Models;
using WebApplication1.Models.DTOs;

namespace Glamora_Saloon.Controllers
{
    [RoutePrefix("api/login")]
    public class LoginController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        private static readonly Dictionary<string, string> CustomerOtps = new Dictionary<string, string>();

        // -------------------------------
        // Helpers
        // -------------------------------
        private string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password.Trim());
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        //private string GenerateJwtToken(string id, string name, string role)
        //{
        //    var key = Encoding.ASCII.GetBytes(ConfigurationManager.AppSettings["JwtSecret"]);
        //    var tokenHandler = new JwtSecurityTokenHandler();

        //    var descriptor = new SecurityTokenDescriptor
        //    {
        //        Subject = new ClaimsIdentity(new[] {
        //            new Claim(ClaimTypes.NameIdentifier, id),
        //            new Claim(ClaimTypes.Name, name),
        //            new Claim(ClaimTypes.Role, role)
        //        }),
        //        Expires = DateTime.UtcNow.AddHours(1),
        //        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        //    };

        //    var token = tokenHandler.CreateToken(descriptor);
        //    return tokenHandler.WriteToken(token);
        //}

        // ============================
        // GET METHODS
        // ============================

        // Health check
        [HttpGet]
        [Route("ping")]
        public HttpResponseMessage Ping()
        {
            return Request.CreateResponse(HttpStatusCode.OK, new { status = "API is running" });
        }

        // Customers list (lightweight projection)
        [HttpGet]
        [Route("customers")]
        public HttpResponseMessage GetCustomers()
        {
            var customers = db.PlatformCustomers
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.Email,
                    c.PhoneNumber,
                    c.Status,
                    c.CreatedAt
                }).ToList();

            return Request.CreateResponse(HttpStatusCode.OK, customers);
        }

        // Customer by id
        [HttpGet]
        [Route("customers/{id:guid}")]
        public HttpResponseMessage GetCustomerById(Guid id)
        {
            var customer = db.PlatformCustomers
                .Where(c => c.CustomerId == id)
                .Select(c => new
                {
                    c.CustomerId,
                    c.FullName,
                    c.Email,
                    c.PhoneNumber,
                    c.Status,
                    c.CreatedAt
                })
                .FirstOrDefault();

            if (customer == null)
                return Request.CreateResponse(HttpStatusCode.NotFound, "Customer not found");

            return Request.CreateResponse(HttpStatusCode.OK, customer);
        }

        // Staff list
        [HttpGet]
        [Route("staffs")]
        public HttpResponseMessage GetStaffs()
        {
            var staffs = db.Staffs
                .Select(s => new
                {
                    s.StaffId,
                    s.FullName,
                    s.Email,
                    s.PhoneNumber,
                    s.IsActive,
                    s.DateOfJoining
                }).ToList();

            return Request.CreateResponse(HttpStatusCode.OK, staffs);
        }

        // Staff by id
        [HttpGet]
        [Route("staffs/{id:guid}")]
        public HttpResponseMessage GetStaffById(Guid id)
        {
            var staff = db.Staffs
                .Where(s => s.StaffId == id)
                .Select(s => new
                {
                    s.StaffId,
                    s.FullName,
                    s.Email,
                    s.PhoneNumber,
                    s.IsActive,
                    s.DateOfJoining
                })
                .FirstOrDefault();

            if (staff == null)
                return Request.CreateResponse(HttpStatusCode.NotFound, "Staff not found");

            return Request.CreateResponse(HttpStatusCode.OK, staff);
        }

        // Salon owners list
        [HttpGet]
        [Route("owners")]
        public HttpResponseMessage GetSalonOwners()
        {
            var owners = db.SalonOwners
                .Select(o => new
                {
                    o.OwnerId,
                    o.FullName,
                    o.Email,
                    o.PhoneNumber,
                    o.SalonName,
                    o.City,
                    o.State,
                    o.CreatedAt,
                    o.IsActive
                }).ToList();

            return Request.CreateResponse(HttpStatusCode.OK, owners);
        }

        // Salon owner by id
        [HttpGet]
        [Route("owners/{id:guid}")]
        public HttpResponseMessage GetSalonOwnerById(Guid id)
        {
            var owner = db.SalonOwners
                .Where(o => o.OwnerId == id)
                .Select(o => new
                {
                    o.OwnerId,
                    o.FullName,
                    o.Email,
                    o.PhoneNumber,
                    o.SalonName,
                    o.City,
                    o.State,
                    o.CreatedAt,
                    o.IsActive
                })
                .FirstOrDefault();

            if (owner == null)
                return Request.CreateResponse(HttpStatusCode.NotFound, "Owner not found");

            return Request.CreateResponse(HttpStatusCode.OK, owner);
        }

        // ============================
        // POST METHODS (Auth + Register)
        // ============================

        // Admin Login
        [HttpPost]
        [Route("admin")]
        public HttpResponseMessage AdminLogin(LoginDto login)
        {
            if (string.IsNullOrWhiteSpace(login.Username) || string.IsNullOrWhiteSpace(login.Password))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Username and Password are required.");

            var hashedPassword = HashPassword(login.Password.Trim());
            var user = db.Users.FirstOrDefault(u => u.Username == login.Username.Trim() && u.PasswordHash == hashedPassword);

            if (user == null)
                return Request.CreateResponse(HttpStatusCode.Unauthorized, "Invalid credentials");

            var roleName = db.Roles.FirstOrDefault(r => r.RoleId == user.RoleId)?.RoleName ?? "Admin";

            // 🔸 Removed token generation and return
            return Request.CreateResponse(HttpStatusCode.OK, new
            {
                Role = roleName,
                Username = user.Username
            });
        }


        // 🔐 Staff Login
        [HttpPost]
        [Route("staff")]
        public HttpResponseMessage StaffLogin(LoginDto login)
        {
            if (string.IsNullOrWhiteSpace(login.Username) || string.IsNullOrWhiteSpace(login.Password))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Username and Password are required.");

            var hashedPassword = HashPassword(login.Password.Trim());

            var staff = db.Staffs.FirstOrDefault(s =>
                s.Email.Trim().ToLower() == login.Username.Trim().ToLower() &&
                s.PasswordHash == hashedPassword);

            if (staff == null)
                return Request.CreateResponse(HttpStatusCode.Unauthorized, "Invalid credentials");

            if (!staff.IsActive.GetValueOrDefault())
                return Request.CreateResponse(HttpStatusCode.Forbidden, "Account is not active");

            // 🔸 Removed token generation
            return Request.CreateResponse(HttpStatusCode.OK, new
            {
                Role = "Staff",
                Name = staff.FullName,
                StaffId = staff.StaffId
            });
        }



        // Customer Login (email + password)
        [HttpPost]
        [Route("customer")]
        public HttpResponseMessage CustomerLogin(LoginDto login)
        {
            if (string.IsNullOrWhiteSpace(login.Username) || string.IsNullOrWhiteSpace(login.Password))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Username and Password are required.");

            string email = login.Username.Trim().ToLower();
            string hashedPassword = HashPassword(login.Password.Trim());

            var customer = db.PlatformCustomers
                .FirstOrDefault(c => c.Email.ToLower() == email && c.PasswordHash == hashedPassword);

            if (customer == null)
                return Request.CreateResponse(HttpStatusCode.Unauthorized, "Invalid credentials");

            if (customer.Status != "Active")
                return Request.CreateResponse(HttpStatusCode.Forbidden, "Account is not active");

            // Removed token generation
            return Request.CreateResponse(HttpStatusCode.OK, new
            {
                Role = "Customer",
                Name = customer.FullName,
                CustomerId = customer.CustomerId
            });
        }

        // 🧾 Staff Registration
        [HttpPost]
        [Route("register/staff")]
        public HttpResponseMessage RegisterStaff(StaffRegisterDto dto)
        {
            if (db.Staffs.Any(s => s.Email == dto.Email))
                return Request.CreateResponse(HttpStatusCode.Conflict, "Email already exists");

            Guid currentSalonId = new Guid("00000000-0000-0000-0000-000000000021"); // ✅ same as StaffController

            var staff = new Staff
            {
                StaffId = Guid.NewGuid(),
                FullName = dto.FullName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                PasswordHash = HashPassword(dto.Password),
                Gender = dto.Gender,
                Specializations = dto.Specializations,
                IsActive = true,
                DateOfJoining = DateTime.Now,
                SalonId = currentSalonId   // ✅ required to avoid DbUpdateException
            };

            db.Staffs.Add(staff);
            db.SaveChanges();
            return Request.CreateResponse(HttpStatusCode.Created, "Staff registered successfully");
        }


        // Customer Registration
        [HttpPost]
        [Route("register/customer")]
        public HttpResponseMessage RegisterCustomer(CustomerRegisterDto dto)
        {
            if (dto == null)
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Invalid request.");
            if (string.IsNullOrWhiteSpace(dto.Email))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Email is required.");
            if (string.IsNullOrWhiteSpace(dto.PhoneNumber))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Phone number is required.");
            if (string.IsNullOrWhiteSpace(dto.Password))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Password is required.");

            // Normalize inputs
            var normalizedEmail = dto.Email.Trim().ToLower();
            var normalizedPhone = dto.PhoneNumber.Trim();
            var normalizedFullName = dto.FullName?.Trim();
            var normalizedGender = dto.Gender?.Trim();

            // Normalize DB side too (Trim + ToLower) and null-safe
            bool emailExists = db.PlatformCustomers.Any(p =>
                p.Email != null && p.Email.Trim().ToLower() == normalizedEmail);

            if (emailExists)
                return Request.CreateResponse(HttpStatusCode.Conflict, new { message = "Email already exists!" });

            bool phoneExists = db.PlatformCustomers.Any(p =>
                p.PhoneNumber != null && p.PhoneNumber.Trim() == normalizedPhone);

            if (phoneExists)
                return Request.CreateResponse(HttpStatusCode.Conflict, new { message = "Phone number already exists!" });

            var customer = new PlatformCustomer
            {
                CustomerId = Guid.NewGuid(),
                FullName = normalizedFullName,
                PhoneNumber = normalizedPhone,
                Email = normalizedEmail,
                Gender = normalizedGender,
                PasswordHash = HashPassword(dto.Password.Trim()),
                CreatedAt = DateTime.UtcNow,
                Status = "Active",
                TermsAccepted = dto.TermsAccepted,

                DateOfBirth = dto.DateOfBirth,
                AnniversaryDate = dto.AnniversaryDate
            };

            db.PlatformCustomers.Add(customer);

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException dbEx)
            {
                // Map unique-index violations to 409
                var message = dbEx.InnerException?.InnerException?.Message ?? dbEx.Message;

                if (message.IndexOf("Email", StringComparison.OrdinalIgnoreCase) >= 0)
                    return Request.CreateResponse(HttpStatusCode.Conflict, new { message = "Email already exists!" });

                if (message.IndexOf("Phone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("PhoneNumber", StringComparison.OrdinalIgnoreCase) >= 0)
                    return Request.CreateResponse(HttpStatusCode.Conflict, new { message = "Phone number already exists!" });

                return Request.CreateResponse(HttpStatusCode.InternalServerError, new { message = "Could not register customer." });
            }
            catch (DbEntityValidationException valEx)
            {
                var errors = valEx.EntityValidationErrors
                    .SelectMany(e => e.ValidationErrors)
                    .Select(e => e.ErrorMessage);
                return Request.CreateResponse(HttpStatusCode.BadRequest, new { message = string.Join("; ", errors) });
            }

            return Request.CreateResponse(HttpStatusCode.Created, new { message = "Customer registered successfully" });
        }

        // Salon Owner Registration
        [HttpPost]
        [Route("register/owner")]
        public HttpResponseMessage RegisterSalonOwner(SalonOwnerDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.EmailAddress) || string.IsNullOrWhiteSpace(dto.Password))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Email and Password are required.");

            var email = dto.EmailAddress.Trim().ToLower();

            if (db.Users.Any(u => u.Username.ToLower() == email) ||
                db.SalonOwners.Any(o => o.Email.ToLower() == email))
                return Request.CreateResponse(HttpStatusCode.Conflict, "Email already exists.");

            var passwordHash = HashPassword(dto.Password.Trim());

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Username = email,
                PasswordHash = passwordHash,
                RoleId = db.Roles.FirstOrDefault(r => r.RoleName == "Admin")?.RoleId ?? 0,
                LastLogin = DateTime.UtcNow,
                IsActive = true
            };
            db.Users.Add(user);

            var owner = new SalonOwner
            {
                OwnerId = Guid.NewGuid(),
                UserId = user.UserId,
                FullName = dto.FullName?.Trim(),
                Email = dto.EmailAddress.Trim(),
                PhoneNumber = dto.PhoneNumber?.Trim(),
                Gender = dto.Gender?.Trim(),
                DateOfBirth = dto.DateOfBirth,
                SalonName = dto.SalonName?.Trim(),
                SalonType = dto.SalonType?.Trim(),
                GSTNumber = dto.GSTNumber?.Trim(),
                ServicesOffered = string.Join(",", dto.ServicesOffered ?? new string[0]),
                StreetAddress = dto.StreetAddress?.Trim(),
                City = dto.City?.Trim(),
                State = dto.State?.Trim(),
                Country = dto.Country?.Trim(),
                PinCode = dto.PinCode?.Trim(),
                OpeningTime = dto.OpeningTime,
                ClosingTime = dto.ClosingTime,
                TermsAccepted = dto.TermsAccepted,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                PasswordHash = passwordHash
            };
            db.SalonOwners.Add(owner);
            db.SaveChanges();
            return Request.CreateResponse(HttpStatusCode.Created, "Salon owner registered successfully.");
        }

        // ============================
        // OTP + Password reset
        // ============================

        [HttpPost]
        [Route("send-otp")]
        public HttpResponseMessage SendOtp(ForgotPasswordRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.EmailOrPhone))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Email is required.");

            var email = request.EmailOrPhone.Trim().ToLower();
            var user = db.PlatformCustomers.FirstOrDefault(x => x.Email.ToLower() == email);

            if (user == null)
                return Request.CreateResponse(HttpStatusCode.NotFound, "Email not registered.");

            string otp = new Random().Next(100000, 999999).ToString();
            CustomerOtps[email] = otp;

            try
            {
                SendOtpEmail(email, otp);
                return Request.CreateResponse(HttpStatusCode.OK, "OTP sent to your email.");
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, "Failed to send OTP: " + ex.Message);
            }
        }

        [HttpPost]
        [Route("verify-otp")]
        public HttpResponseMessage VerifyOtp(ForgotPasswordResetDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.EmailOrPhone) || string.IsNullOrWhiteSpace(dto.OTP))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Email and OTP are required.");

            string email = dto.EmailOrPhone.Trim().ToLower();

            if (CustomerOtps.TryGetValue(email, out string code) && code == dto.OTP)
            {
                CustomerOtps.Remove(email);
                return Request.CreateResponse(HttpStatusCode.OK, new { verified = true });
            }

            return Request.CreateResponse(HttpStatusCode.OK, new { verified = false });
        }

        [HttpPost]
        [Route("reset-password")]
        public HttpResponseMessage ResetPassword(ForgotPasswordResetDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.EmailOrPhone) || string.IsNullOrWhiteSpace(dto.NewPassword))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Email and New Password are required.");

            var email = dto.EmailOrPhone.Trim().ToLower();
            var customer = db.PlatformCustomers.FirstOrDefault(c => c.Email.ToLower() == email);

            if (customer == null)
                return Request.CreateResponse(HttpStatusCode.NotFound, "Customer not found.");

            customer.PasswordHash = HashPassword(dto.NewPassword.Trim());
            db.SaveChanges();

            return Request.CreateResponse(HttpStatusCode.OK, "Password reset successfully.");
        }

        // -------------------------------
        // Email (OTP) helper
        // -------------------------------
        private void SendOtpEmail(string toEmail, string otp)
        {
            try
            {
                var fromEmail = "technosolution.its@gmail.com";
                var fromPassword = "havsplurgicawxlp"; // consider moving to config/secret store

                var smtp = new SmtpClient("smtp.gmail.com", 587)
                {
                    Credentials = new NetworkCredential(fromEmail, fromPassword),
                    EnableSsl = true
                };

                var mail = new MailMessage(fromEmail, toEmail)
                {
                    Subject = "Glamoraa OTP - Password Reset",
                    Body = $"Your OTP code is: {otp}. It is valid for 10 minutes.",
                    IsBodyHtml = false
                };

                smtp.Send(mail);
            }
            catch (SmtpException smtpEx)
            {
                throw new Exception("SMTP error: " + smtpEx.Message +
                    (smtpEx.InnerException != null ? " | Inner: " + smtpEx.InnerException.Message : ""));
            }
            catch (Exception ex)
            {
                throw new Exception("Unexpected error while sending email: " + ex.Message +
                    (ex.InnerException != null ? " | Inner: " + ex.InnerException.Message : ""));
            }
        }
    }
}
