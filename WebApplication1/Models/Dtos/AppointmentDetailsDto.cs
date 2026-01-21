using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.DTOs
{
    public class AppointmentDetailsDto
    {
        public Guid AppointmentId { get; set; }
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; }      // Add CustomerName (or full details)
        public DateTime AppointmentDate { get; set; }
        public string StartTime { get; set; }

        public string Status { get; set; }
        public List<BookedServiceDto> Services { get; set; }
        // public virtual Customer Customer { get; set; }
        //  public string CustomerEmail { get; set; }  // ✅ added
        public string CustomerPhone { get; set; } // add
        public string StylistName { get; set; }   // add
        public string Type { get; set; }          // optional, if you track type
        public string ServiceName { get; set; }   // add for first service name

        public string AssignedStaffName { get; set; }
    }
    public class RescheduleDto
    {
        public DateTime BookingDate { get; set; }     // yyyy-MM-dd
        public string PreferredTime { get; set; }     // "HH:mm" or "HH:mm:ss"

        public Guid? AssignedStaffId { get; set; } // ← NEW

        // NEW fields
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public List<Guid> ServiceIds { get; set; }

    }
}