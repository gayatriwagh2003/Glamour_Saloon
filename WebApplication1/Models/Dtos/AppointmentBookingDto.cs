using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.DTOs
{
    public class AppointmentBookingDto
    {
        public Guid? CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public Guid SalonId { get; set; }
        public Guid BranchId { get; set; }
        public DateTime BookingDate { get; set; }
        public string PreferredTime { get; set; }
        public string Status { get; set; }
        public decimal FullAmount { get; set; }
        public decimal? TokenAmount { get; set; }

       
        public List<SelectedServiceDto> SelectedServices { get; set; }
    }

    public class SelectedServiceDto
    {
        public Guid ServiceId { get; set; }
        public int SubServiceId { get; set; }
        public Guid? AssignedStaffId { get; set; }
        public decimal Price { get; set; }
        public int DurationMins { get; set; }
    }

}