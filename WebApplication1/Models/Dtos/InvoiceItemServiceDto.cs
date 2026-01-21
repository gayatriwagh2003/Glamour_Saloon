using System;

namespace WebApplication1.Models.Dtos
{
    public class InvoiceItemServiceDto
    {
        public int? AppointmentServiceId { get; set; }  // nullable
        public Guid? ServiceId { get; set; }
        public int? SubServiceId { get; set; }
        public Guid StaffId { get; set; }
        public string QuickAddServices { get; set; } // optional
        public string ServiceName { get; set; }
        public string StaffName { get; set; }
        public decimal PriceAtBooking { get; set; }
        public decimal GstRatePercent { get; set; }
        public decimal GstAmount => PriceAtBooking * GstRatePercent / 100m;
        public string Notes { get; set; }  // Added Notes here


    }
}