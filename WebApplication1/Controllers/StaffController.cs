using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;
using WebApplication1.Models.DTOs;
using System.IO;
using System.Net.Http;
using System.Web;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Data.Entity.Infrastructure;  // Add this line to resolve the DbUpdateException error


// -----------------------------------------------------------------------------
// Built-in PBKDF2 password hasher (no external packages).
// Stores as "iterations:saltBase64:hashBase64" in PasswordHash column.
// -----------------------------------------------------------------------------
public static class PasswordHasher
{
    private const int Iterations = 200000; // tune as per server capacity
    private const int SaltSize = 16;       // 128-bit
    private const int KeySize = 32;        // 256-bit

    public static string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password)) return null;

        byte[] salt = new byte[SaltSize];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);

        byte[] key;
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            key = pbkdf2.GetBytes(KeySize);

        return $"{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string stored)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(stored)) return false;

        var parts = stored.Split(':');
        if (parts.Length != 3) return false;

        int iterations = int.Parse(parts[0]);
        byte[] salt = Convert.FromBase64String(parts[1]);
        byte[] key = Convert.FromBase64String(parts[2]);

        byte[] check;
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations))
            check = pbkdf2.GetBytes(key.Length);

        int diff = 0;
        for (int i = 0; i < key.Length; i++) diff |= key[i] ^ check[i];
        return diff == 0;
    }
}

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/staff")]
    public class StaffController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        // ------------------------- helper to read GUID from a header (requested) -------------------------
        private Guid? GetGuidHeader(string name)
        {
            try
            {
                var values = Request?.Headers?.GetValues(name);
                var s = values?.FirstOrDefault();
                if (Guid.TryParse(s, out var g)) return g;
            }
            catch { /* ignore */ }
            return null;
        }

        // ------------------------- additional safe helpers -------------------------
        private static Guid? TryParseGuid(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            return Guid.TryParse(s, out var g) ? (Guid?)g : null;
        }

        private Guid? GetUserIdFromContextOrHeader()
        {
            var ci = User as ClaimsPrincipal;
            var idStr =
                ci?.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                ci?.FindFirst("sub")?.Value ??
                ci?.FindFirst("userId")?.Value ??
                Request?.Headers?.GetValues("X-UserId")?.FirstOrDefault();

            return TryParseGuid(idStr);
        }

        private Guid? GetBranchIdFromContextOrHeader()
        {
            var ci = User as ClaimsPrincipal;
            var brStr =
                ci?.FindFirst("branchId")?.Value ??
                Request?.Headers?.GetValues("X-BranchId")?.FirstOrDefault();

            return TryParseGuid(brStr);
        }

        private Guid? GetFirstBranchIdForSalon(Guid salonId)
        {
            return db.Branches
                     .Where(b => b.SalonId == salonId)
                     .OrderBy(b => b.BranchName)
                     .Select(b => (Guid?)b.BranchId)
                     .FirstOrDefault();
        }

        private Guid? GetSafeBranchId(Guid salonId, Guid? preferred)
        {
            // 1) Prefer provided value
            if (preferred.HasValue) return preferred;

            // 2) From context/header
            var fromCtx = GetBranchIdFromContextOrHeader();
            if (fromCtx.HasValue) return fromCtx;

            // 3) First existing branch for salon
            var first = GetFirstBranchIdForSalon(salonId);
            if (first.HasValue) return first;

            // 4) Static fallback (ensure exists)
            var staticBranch = new Guid("00000000-0000-0000-0000-000000000031");
            var exists = db.Branches.Any(b => b.BranchId == staticBranch && b.SalonId == salonId);
            return exists ? (Guid?)staticBranch : null;
        }

        // ------------------------- Staff CRUD -------------------------

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAllStaff()
        {
            var staffList = db.Staffs.Select(s => new StaffDto
            {
                StaffId = s.StaffId,
                FullName = s.FullName,
                PhoneNumber = s.PhoneNumber,
                Email = s.Email,
                Specializations = s.Specializations,
                Gender = s.Gender,
                IsActive = (bool)s.IsActive,
                DateOfJoining = s.DateOfJoining,
                BranchId = s.BranchId
            }).ToList();

            return Ok(staffList);
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetStaffById(Guid id)
        {
            var staff = db.Staffs.Find(id);
            if (staff == null) return NotFound();

            return Ok(new StaffDto
            {
                StaffId = staff.StaffId,
                FullName = staff.FullName,
                PhoneNumber = staff.PhoneNumber,
                Email = staff.Email,
                Specializations = staff.Specializations,
                Gender = staff.Gender,
                IsActive = (bool)staff.IsActive,
                DateOfJoining = staff.DateOfJoining,
                BranchId = staff.BranchId,
                ProfilePictureUrl = staff.ProfilePictureUrl
            });
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateStaff([FromBody] StaffDto dto)
        {
            if (dto == null) return BadRequest("Payload required.");

            // Validate required fields
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return BadRequest("Full name is required.");
            if (string.IsNullOrWhiteSpace(dto.Email))
                return BadRequest("Email is required.");

            // Static salon ID you are using
            var salonId = new Guid("00000000-0000-0000-0000-000000000021");

            // Resolve UserId (body → header/claims)
            var effectiveUserId = dto.UserId ?? GetUserIdFromContextOrHeader();

            // Resolve BranchId (body → header/claims → first of salon → static known)
            var preferredBranch = dto.BranchId ?? GetGuidHeader("X-BranchId");
            var effectiveBranchId = GetSafeBranchId(salonId, preferredBranch);

            // Validate BranchId
            if (!db.Branches.Any(b => b.BranchId == effectiveBranchId))
            {
                return BadRequest("Invalid BranchId.");
            }

            // Create the staff entity
            var staff = new Staff
            {
                StaffId = Guid.NewGuid(),
                FullName = dto.FullName?.Trim(),
                PhoneNumber = dto.PhoneNumber,
                Email = dto.Email,
                Specializations = dto.Specializations,
                Gender = dto.Gender,
                IsActive = dto.IsActive, // or true as default
                DateOfJoining = dto.DateOfJoining ?? DateTime.Now,
                SalonId = salonId,
                BranchId = effectiveBranchId,
                PasswordHash = string.IsNullOrWhiteSpace(dto.Password) ? null : PasswordHasher.Hash(dto.Password),
                ProfilePictureUrl = dto.ProfilePictureUrl,
                UserId = effectiveUserId
            };

            try
            {
                db.Staffs.Add(staff);
                db.SaveChanges();  // Save the changes to the database
                return Ok(staff.StaffId);
            }
            catch (DbUpdateException dbEx)
            {
                // Log the inner exception or inspect it
                Console.WriteLine(dbEx.InnerException?.Message ?? dbEx.Message);
                return InternalServerError(dbEx);
            }
        }


        [HttpPut]
        [Route("{id:guid}")]
        public IHttpActionResult UpdateStaff(Guid id, [FromBody] StaffDto dto)
        {
            var staff = db.Staffs.Find(id);
            if (staff == null) return NotFound();

            staff.FullName = dto.FullName;
            staff.PhoneNumber = dto.PhoneNumber;
            staff.Email = dto.Email;
            staff.Specializations = dto.Specializations;
            staff.Gender = dto.Gender;
            staff.IsActive = dto.IsActive;

            if (dto.DateOfJoining.HasValue)
                staff.DateOfJoining = dto.DateOfJoining;

            if (dto.BranchId.HasValue)
                staff.BranchId = dto.BranchId;

            if (!string.IsNullOrWhiteSpace(dto.ProfilePictureUrl))
                staff.ProfilePictureUrl = dto.ProfilePictureUrl;

            // If you allow changing owner user and column exists:
            // if (dto.UserId.HasValue) staff.UserId = dto.UserId.Value;

            db.SaveChanges();
            return Ok("Updated");
        }

        [HttpDelete]
        [Route("{id:guid}")]
        public IHttpActionResult DeleteStaff(Guid id)
        {
            var staff = db.Staffs.Find(id);
            if (staff == null) return NotFound();

            db.Staffs.Remove(staff);
            db.SaveChanges();
            return Ok("Staff deleted");
        }

        // ------------------------- Attendance APIs -------------------------

        [HttpGet]
        [Route("attendance")]
        public IHttpActionResult GetAllAttendanceLogs()
        {
            var logs = db.StaffAttendances
                .OrderByDescending(x => x.AttendanceDate)
                .Select(x => new StaffAttendanceDto
                {
                    AttendanceId = x.AttendanceId,
                    StaffId = x.StaffId,
                    Date = x.AttendanceDate,
                    CheckInTime = x.CheckInTime,
                    CheckOutTime = x.CheckOutTime,
                    Status = x.Status,
                    Notes = x.Notes
                }).ToList();

            return Ok(logs);
        }

        [HttpGet]
        [Route("attendance/by-date")]
        public IHttpActionResult GetAttendanceByDate(DateTime date)
        {
            var logs = db.StaffAttendances
                .Where(x => DbFunctions.TruncateTime(x.AttendanceDate) == DbFunctions.TruncateTime(date))
                .ToList();

            if (!logs.Any()) return Ok(new List<StaffAttendanceDto>());

            var attendanceIds = logs.Select(l => l.AttendanceId).ToList();
            var allBreaks = db.StaffBreaks
                .Where(b => attendanceIds.Contains(b.AttendanceId))
                .ToList();

            var breaksLookup = allBreaks.ToLookup(b => b.AttendanceId);

            var result = logs.Select(log =>
            {
                var breaksForThisLog = breaksLookup[log.AttendanceId];
                var totalBreakMinutes = breaksForThisLog.Sum(b => (b.BreakEndTime - b.BreakStartTime).TotalMinutes);

                string formattedBreakDuration = "—";
                if (totalBreakMinutes > 0)
                {
                    TimeSpan bt = TimeSpan.FromMinutes(totalBreakMinutes);
                    int h = (int)bt.TotalHours;
                    int m = bt.Minutes;
                    formattedBreakDuration = h > 0 ? $"{h} Hour{(h > 1 ? "s" : "")}{(m > 0 ? $" {m} Min" : "")}" : $"{m} Min";
                }

                string formattedTotalHours = "--";
                if (log.CheckOutTime.HasValue && log.CheckInTime.HasValue)
                {
                    var netWorkMinutes = (log.CheckOutTime.Value - log.CheckInTime.Value).TotalMinutes - totalBreakMinutes;
                    if (netWorkMinutes > 0)
                    {
                        TimeSpan wt = TimeSpan.FromMinutes(netWorkMinutes);
                        int h = (int)wt.TotalHours;
                        int m = wt.Minutes;
                        formattedTotalHours = h > 0 ? $"{h} Hour{(h > 1 ? "s" : "")}{(m > 0 ? $" {m} Min" : "")}" : $"{m} Min";
                    }
                }

                return new StaffAttendanceDto
                {
                    AttendanceId = log.AttendanceId,
                    StaffId = log.StaffId,
                    Date = log.AttendanceDate,
                    CheckInTime = log.CheckInTime,
                    CheckOutTime = log.CheckOutTime,
                    Status = log.Status,
                    Notes = log.Notes,
                    BreakInfo = formattedBreakDuration,
                    TotalHours = formattedTotalHours
                };
            }).ToList();

            return Ok(result);
        }

        [HttpGet]
        [Route("attendance/{staffId:guid}/{date}")]
        public IHttpActionResult GetAttendanceForStaffOnDate(Guid staffId, string date)
        {
            if (!DateTime.TryParse(date, out DateTime parsedDate))
                return BadRequest("Invalid date format.");

            parsedDate = parsedDate.Date;

            var attendance = db.StaffAttendances
                .FirstOrDefault(a =>
                    a.StaffId == staffId &&
                    DbFunctions.TruncateTime(a.AttendanceDate) == DbFunctions.TruncateTime(parsedDate));

            if (attendance == null) return NotFound();

            return Ok(new StaffAttendanceDto
            {
                AttendanceId = attendance.AttendanceId,
                StaffId = attendance.StaffId,
                Date = attendance.AttendanceDate,
                CheckInTime = attendance.CheckInTime,
                CheckOutTime = attendance.CheckOutTime,
                Status = attendance.Status,
                Notes = attendance.Notes
            });
        }

        [HttpPost]
        [Route("attendance")]
        public IHttpActionResult AddOrUpdateAttendance([FromBody] StaffAttendanceDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            StaffAttendance attendanceRecord = null;

            if (dto.AttendanceId > 0)
            {
                attendanceRecord = db.StaffAttendances.Find(dto.AttendanceId);
            }
            else
            {
                var day = dto.Date.Date;
                attendanceRecord = db.StaffAttendances
                    .FirstOrDefault(a =>
                        a.StaffId == dto.StaffId &&
                        DbFunctions.TruncateTime(a.AttendanceDate) == DbFunctions.TruncateTime(day));
            }

            if (attendanceRecord != null)
            {
                attendanceRecord.Status = dto.Status ?? attendanceRecord.Status;
                attendanceRecord.CheckInTime = dto.CheckInTime;
                attendanceRecord.CheckOutTime = dto.CheckOutTime;
                attendanceRecord.Notes = dto.Notes;

                db.SaveChanges();
                return Ok("Attendance updated successfully.");
            }
            else
            {
                var newAttendance = new StaffAttendance
                {
                    StaffId = dto.StaffId,
                    AttendanceDate = dto.Date.Date,
                    CheckInTime = dto.CheckInTime,
                    CheckOutTime = dto.CheckOutTime,
                    Status = dto.Status ?? "Present",
                    Notes = dto.Notes ?? ""
                };
                db.StaffAttendances.Add(newAttendance);
                db.SaveChanges();
                return Ok("Attendance created successfully.");
            }
        }

        [HttpPost]
        [Route("attendance/mark-leave")]
        public IHttpActionResult MarkLeave([FromBody] StaffAttendanceDto dto)
        {
            var today = dto.Date.Date;

            var existing = db.StaffAttendances.FirstOrDefault(a =>
                a.StaffId == dto.StaffId && a.AttendanceDate == today);

            if (existing != null)
                return BadRequest("Attendance already marked for today.");

            db.StaffAttendances.Add(new StaffAttendance
            {
                StaffId = dto.StaffId,
                AttendanceDate = today,
                Status = "Leave",
                Notes = dto.Notes ?? "Marked as Leave"
            });

            db.SaveChanges();
            return Ok("Leave marked.");
        }

        [HttpDelete]
        [Route("attendance/{attendanceId:int}")]
        public IHttpActionResult DeleteAttendance(int attendanceId)
        {
            var attendance = db.StaffAttendances.Find(attendanceId);
            if (attendance == null) return NotFound();

            var breaks = db.StaffBreaks.Where(b => b.AttendanceId == attendanceId);
            db.StaffBreaks.RemoveRange(breaks);

            db.StaffAttendances.Remove(attendance);
            db.SaveChanges();

            return Ok("Attendance record deleted successfully.");
        }

        [HttpGet]
        [Route("{id:guid}/attendance/logs")]
        public IHttpActionResult GetAttendanceLogs(Guid id)
        {
            var records = db.StaffAttendances
                .Where(x => x.StaffId == id)
                .OrderByDescending(x => x.AttendanceDate)
                .Select(x => new StaffAttendanceDto
                {
                    AttendanceId = x.AttendanceId,
                    StaffId = x.StaffId,
                    Date = x.AttendanceDate,
                    CheckInTime = x.CheckInTime,
                    CheckOutTime = x.CheckOutTime,
                    Status = x.Status,
                    Notes = x.Notes
                }).ToList();

            return Ok(records);
        }

        [HttpPost]
        [Route("{id:guid}/services")]
        public IHttpActionResult AssignServicesToStaff(Guid id, [FromBody] List<Guid> serviceIds)
        {
            var existing = db.StaffServices.Where(ss => ss.StaffId == id);
            db.StaffServices.RemoveRange(existing);

            foreach (var sid in serviceIds)
            {
                db.StaffServices.Add(new StaffService
                {
                    StaffId = id,
                    ServiceId = sid
                });
            }

            db.SaveChanges();
            return Ok("Services updated");
        }

        [HttpPost]
        [Route("{id:guid}/subservices")]
        public IHttpActionResult AssignSubServicesToStaff(Guid id, [FromBody] List<int> subServiceIds)
        {
            var existing = db.StaffSubServices.Where(ss => ss.StaffId == id);
            db.StaffSubServices.RemoveRange(existing);

            foreach (var sid in subServiceIds)
            {
                db.StaffSubServices.Add(new StaffSubService
                {
                    StaffId = id,
                    SubServiceId = sid
                });
            }

            db.SaveChanges();
            return Ok("Sub-services updated");
        }

        // ------------------------- Schedule API -------------------------

        [HttpGet]
        [Route("schedules")]
        public IHttpActionResult GetSchedulePerStaffInDateRange(DateTime startDate, DateTime endDate)
        {
            var staffList = db.Staffs.Where(s => s.IsActive == true).ToList();
            var schedules = db.StaffWorkingHours.ToList();
            var overrides = db.StaffAvailabilityOverrides
                             .Where(o => o.Date >= startDate && o.Date <= endDate)
                             .ToList();

            var result = new List<object>();

            foreach (var staff in staffList)
            {
                for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
                {
                    var schedule = schedules.FirstOrDefault(x =>
                        x.StaffId == staff.StaffId &&
                        DbFunctions.TruncateTime(x.ShiftDate) == DbFunctions.TruncateTime(date));

                    var overrideEntry = overrides.FirstOrDefault(o =>
                        o.StaffId == staff.StaffId &&
                        DbFunctions.TruncateTime(o.Date) == DbFunctions.TruncateTime(date));

                    string status = "off";
                    string startTime = null;
                    string endTime = null;

                    if (overrideEntry != null && overrideEntry.IsAvailable == false)
                    {
                        status = "on-leave";
                    }
                    else if (schedule != null)
                    {
                        status = "working";
                        startTime = schedule.ShiftStartTime.ToString(@"hh\:mm");
                        endTime = schedule.ShiftEndTime.ToString(@"hh\:mm");
                    }

                    result.Add(new
                    {
                        staffId = staff.StaffId,
                        date = date.ToString("yyyy-MM-dd"),
                        status,
                        startTime,
                        endTime
                    });
                }
            }

            return Ok(result);
        }

        // ------------------------- Break APIs -------------------------

        [HttpPost]
        [Route("attendance/{attendanceId:int}/breaks")]
        public IHttpActionResult AddBreak(int attendanceId, [FromBody] StaffBreakDto dto)
        {
            var attendance = db.StaffAttendances.FirstOrDefault(a => a.AttendanceId == attendanceId && a.StaffId == dto.StaffId);
            if (attendance == null)
                return BadRequest("Invalid Attendance ID or Staff mismatch.");

            if (dto.BreakEndTime <= dto.BreakStartTime)
                return BadRequest("Break end time must be after break start time.");

            var breakRecord = new StaffBreak
            {
                BreakId = Guid.NewGuid(),
                AttendanceId = attendanceId,
                StaffId = dto.StaffId,
                BreakStartTime = dto.BreakStartTime,
                BreakEndTime = dto.BreakEndTime,
                BreakReason = dto.BreakReason
            };

            db.StaffBreaks.Add(breakRecord);
            db.SaveChanges();

            return Ok("Break recorded.");
        }

        [HttpGet]
        [Route("attendance/{attendanceId:int}/breaks")]
        public IHttpActionResult GetBreaks(int attendanceId)
        {
            var breaks = db.StaffBreaks
                .Where(b => b.AttendanceId == attendanceId)
                .Select(b => new StaffBreakDto
                {
                    StaffId = b.StaffId,
                    BreakStartTime = b.BreakStartTime,
                    BreakEndTime = b.BreakEndTime,
                    BreakReason = b.BreakReason
                }).ToList();

            return Ok(breaks);
        }

        // ------------------------- File Upload -------------------------

        [HttpPost]
        [Route("upload/profile-picture/{id:guid}")]
        public async Task<IHttpActionResult> UploadProfilePicture(Guid id)
        {
            var staff = db.Staffs.Find(id);
            if (staff == null) return NotFound();

            if (!Request.Content.IsMimeMultipartContent())
                return BadRequest("Unsupported media type");

            var root = HttpContext.Current.Server.MapPath("~/Uploads/Staff/");
            Directory.CreateDirectory(root);

            var provider = new MultipartFormDataStreamProvider(root);
            await Request.Content.ReadAsMultipartAsync(provider);

            var fileData = provider.FileData.FirstOrDefault();
            if (fileData == null) return BadRequest("No file uploaded");

            var originalName = fileData.Headers.ContentDisposition.FileName.Trim('"');
            var extension = Path.GetExtension(originalName);
            var newFileName = $"{Guid.NewGuid()}{extension}";
            var newFilePath = Path.Combine(root, newFileName);

            File.Move(fileData.LocalFileName, newFilePath);

            var virtualPath = $"/Uploads/Staff/{newFileName}";

            staff.ProfilePictureUrl = virtualPath;
            db.SaveChanges();

            return Ok(new { url = virtualPath });
        }
    }
}