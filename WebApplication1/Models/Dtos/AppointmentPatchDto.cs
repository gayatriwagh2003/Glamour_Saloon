using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.Dtos
{
    public class AppointmentPatchDto
    {
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public DateTime? BookingDate { get; set; }   // yyyy-MM-dd
        public string PreferredTime { get; set; }    // HH:mm
        public string Status { get; set; }           // Pending | Completed | Cancelled
        public string AppointmentType { get; set; }  // Walk-in | Online
        public string SpecialRequests { get; set; }

    }
}