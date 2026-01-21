using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using WebApplication1.Models.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/User")]


    public class UserController : ApiController
    {

        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        [HttpGet]
        public IHttpActionResult GetAllUsers([FromUri] bool includeInactive = false)
        {
            var q =
                from u in db.Users
                join r in db.Roles on u.RoleId equals r.RoleId into rr
                from r in rr.DefaultIfEmpty()
                select new
                {
                    u.UserId,
                    u.Username,
                    RoleName = r != null ? r.RoleName : null,
                    u.SalonId,
                    u.BranchId,
                    u.LastLogin,
                    u.IsActive
                };

            if (!includeInactive)
                q = q.Where(x => x.IsActive == true);

            var list = q.ToList();
            return Ok(list);
        }

        [HttpPost]
        public IHttpActionResult AddUser([FromBody] Userdto userDto)
        {
            if (userDto == null) return BadRequest("User data cannot be empty.");
            if (string.IsNullOrWhiteSpace(userDto.Username)) return BadRequest("Username is required.");
            if (string.IsNullOrWhiteSpace(userDto.Password)) return BadRequest("Password is required.");
            if (string.IsNullOrWhiteSpace(userDto.Role)) return BadRequest("Role is required.");

            // Unique username (case-insensitive)
            var exists = db.Users.Any(u => u.Username.ToLower() == userDto.Username.ToLower());
            if (exists) return Content(HttpStatusCode.Conflict, "Username already exists.");

            var role = db.Roles.FirstOrDefault(r => r.RoleName == userDto.Role);
            if (role == null) return BadRequest("Invalid role specified.");

            // TODO: replace with actual current tenant/branch context
            Guid currentSaloonId = new Guid("00000000-0000-0000-0000-000000000021");
            Guid currentBranchId = new Guid("00000000-0000-0000-0000-000000000031");

            var newUser = new User
            {
                UserId = Guid.NewGuid(),
                Username = userDto.Username.Trim(),
                PasswordHash = HashPassword(userDto.Password),
                RoleId = role.RoleId,
                SalonId = currentSaloonId,
                BranchId = currentBranchId,
                LastLogin = DateTime.Now,
                IsActive = true
            };

            db.Users.Add(newUser);
            db.SaveChanges();

            return Ok(new { Message = "User added successfully." });
        }


        [HttpPut]
        [Route("{id}")]
        public IHttpActionResult UpdateUser(Guid id, [FromBody] Userdto userDto)
        {
            var user = db.Users.FirstOrDefault(u => u.UserId == id);
            if (user == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(userDto.Username))
            {
                // prevent duplicate username when changing
                var exists = db.Users.Any(u => u.UserId != id &&
                                               u.Username.ToLower() == userDto.Username.ToLower());
                if (exists) return Content(HttpStatusCode.Conflict, "Username already exists.");
                user.Username = userDto.Username.Trim();
            }

            if (!string.IsNullOrWhiteSpace(userDto.Password))
            {
                user.PasswordHash = HashPassword(userDto.Password);
            }

            if (!string.IsNullOrWhiteSpace(userDto.Role))
            {
                var role = db.Roles.FirstOrDefault(r => r.RoleName == userDto.Role);
                if (role == null) return BadRequest("Invalid role specified.");
                user.RoleId = role.RoleId;
            }

            // If you want to allow toggling active state from UI:
            // if (userDto.IsActive.HasValue) user.IsActive = userDto.IsActive.Value;

            db.SaveChanges();
            return Ok(new { Message = "User updated successfully." });
        }


        [HttpDelete]
        [Route("{id}")]
        public IHttpActionResult DeactivateUser(Guid id)
        {
            var user = db.Users.FirstOrDefault(u => u.UserId == id);
            if (user == null) return NotFound();

            if (user.IsActive == false)
                return StatusCode(HttpStatusCode.NoContent); // already inactive

            user.IsActive = false;
            db.SaveChanges();

            return StatusCode(HttpStatusCode.NoContent);
        }

        private string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }

}