using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.DTOs
{
	public class LoginDto
	{
        public string Username { get; set; }
        public string Password { get; set; }
    }
    public class ForgotPasswordRequestDto
    {
        public string EmailOrPhone { get; set; }
    }

    public class ForgotPasswordResetDto
    {
        public string EmailOrPhone { get; set; }
        public string OTP { get; set; }
        public string NewPassword { get; set; }
    }
}