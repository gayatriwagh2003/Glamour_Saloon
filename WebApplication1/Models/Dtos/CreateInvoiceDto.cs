using System;
using System.Collections.Generic;

namespace WebApplication1.Models.Dtos
{
    public class CreateInvoiceDto
    {
        public Guid CustomerId { get; set; }
        public Guid? AppointmentId { get; set; }
        public int? AppointmentServiceId { get; set; }
        public Guid? ServiceId { get; set; }
        public Guid? SubServiceId { get; set; }
        public Guid? StaffId { get; set; }
        public decimal? PriceAtBooking { get; set; }
        public List<InvoiceItemServiceDto> Services { get; set; } = new List<InvoiceItemServiceDto>();
        public List<InvoiceItemProductDto> Products { get; set; } = new List<InvoiceItemProductDto>();
        public string Notes { get; set; }
        public string PaymentMethod { get; set; }
        public string CouponCode { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TokenPaid { get; set; }
        public int? QuickAddServices { get; set; }
        public Guid CreatedBy { get; set; }
    }
}
