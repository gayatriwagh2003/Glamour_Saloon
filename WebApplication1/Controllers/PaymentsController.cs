using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Http;
using Razorpay.Api;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/payments")]
    public class PaymentsController : ApiController
    {
        private readonly string keyId = ConfigurationManager.AppSettings["RazorpayKeyId"];
        private readonly string keySecret = ConfigurationManager.AppSettings["RazorpayKeySecret"];

        // DTOs
        public class CreateOrderDto
        {
            public decimal amount { get; set; }      // rupees (e.g. 142.10)
            public string currency { get; set; }     // "INR"
            public string receipt { get; set; }      // optional
            public string appointmentId { get; set; }
            public string customerId { get; set; }
            public string couponCode { get; set; }
        }
        public class VerifyDto
        {
            public string razorpay_order_id { get; set; }
            public string razorpay_payment_id { get; set; }
            public string razorpay_signature { get; set; }
            public string appointmentId { get; set; }
            public string customerId { get; set; }
            public decimal totalAmount { get; set; }
            public string couponCode { get; set; }
        }

        // 1) Create Order
        [HttpPost, Route("order")]
        public IHttpActionResult CreateOrder([FromBody] CreateOrderDto dto)
        {
            if (dto == null || dto.amount <= 0) return BadRequest("Invalid amount.");

            var client = new RazorpayClient(keyId, keySecret);

            // amount must be in paise (integer)
            int paise = (int)Math.Round(dto.amount * 100M, MidpointRounding.AwayFromZero);

            var options = new Dictionary<string, object>
        {
            { "amount", paise },
            { "currency", string.IsNullOrWhiteSpace(dto.currency) ? "INR" : dto.currency },
            { "receipt", string.IsNullOrWhiteSpace(dto.receipt) ? $"rcpt_{Guid.NewGuid()}" : dto.receipt },
            { "payment_capture", 1 } // auto-capture
        };

            Order order = client.Order.Create(options);


            return Ok(new
            {
                orderId = order["id"].ToString(),
                amount = (int)order["amount"],         // paise
                currency = order["currency"].ToString(),
                key = keyId
            });
        }

        // 2) Verify signature
        [HttpPost, Route("verify")]
        public IHttpActionResult Verify([FromBody] VerifyDto dto)
        {
            if (dto == null) return BadRequest("No payload.");

            // signature = HMAC_SHA256(orderId + "|" + paymentId, keySecret)
            var payload = $"{dto.razorpay_order_id}|{dto.razorpay_payment_id}";
            var expectedSignature = HmacSha256(payload, keySecret);

            if (!string.Equals(expectedSignature, dto.razorpay_signature, StringComparison.OrdinalIgnoreCase))
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Signature mismatch" });
            }

            // ✅ Verified 
            //    dto.appointmentId / dto.customerId / dto.totalAmount / dto.couponCode use 
            return Ok(new { success = true });
        }

        private static string HmacSha256(string text, string secret)
        {
            using (var hmac = new HMACSHA256(Encoding.ASCII.GetBytes(secret)))
            {
                var hash = hmac.ComputeHash(Encoding.ASCII.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) sb.AppendFormat("{0:x2}", b);
                return sb.ToString();
            }
        }
    }
}
