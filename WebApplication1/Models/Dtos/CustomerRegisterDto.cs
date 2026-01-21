using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.DTOs
{
    public class CustomerRegisterDto
    {
        [Required, StringLength(120)]
        public string FullName { get; set; }

        [Required, StringLength(10, MinimumLength = 10)]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be 10 digits")]
        public string PhoneNumber { get; set; }

        [Required, EmailAddress, StringLength(200)]
        public string Email { get; set; }

        [StringLength(20)]
        public string Gender { get; set; }

        [Required, StringLength(200, MinimumLength = 6)]
        public string Password { get; set; }

        // Optional
        public DateTime? DateOfBirth { get; set; }
        public DateTime? AnniversaryDate { get; set; }
        public bool TermsAccepted { get; set; }
        public bool SubscribeToUpdates { get; set; }
        public bool MarketingConsent { get; set; }
    }
}
