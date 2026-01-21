using System;
using System.Collections.Generic;

using System;
using System.Collections.Generic;

namespace WebApplication1.Models.Dtos
{
    public class StaffDto
    {
        public Guid StaffId { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string Specializations { get; set; }
        public string Gender { get; set; }
        public bool IsActive { get; set; }
        public DateTime? DateOfJoining { get; set; }
        public string Password { get; set; }   // ✅ add this for password hash
        public Guid? BranchId { get; set; }
        public string ProfilePictureUrl { get; set; }
        public Guid? UserId { get; set; }
    }
}