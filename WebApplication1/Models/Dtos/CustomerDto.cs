using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.Dtos
{
	public class CustomerDto
	{
        // Local identity info for salon-specific context
        public string FullName { get; set; }            // Always keep for walk-ins
        public string PhoneNumber { get; set; }         // Always keep for walk-ins
        public string Email { get; set; }               // Optional for walk-ins
        public string Gender { get; set; }              // Optional

        // Salon-specific relationship fields:
        public bool IsMember { get; set; }              // Is this customer a member for this salon?
        public DateTime? LastVisitDate { get; set; }    // Last time they visited this salon
        public decimal AmountSpent { get; set; }        // Total spent in this salon
        public string Status { get; set; }              // Active/Inactive for this salon
        public int? MembershipId { get; set; }          // FK to Memberships if applicable

        // Optional: Platform link
        public Guid? PlatformCustomerId { get; set; }   // Link to global identity
    }
}