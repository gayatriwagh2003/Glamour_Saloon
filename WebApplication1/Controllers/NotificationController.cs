using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;

namespace WebApplication1.Controllers.Admin
{
    [RoutePrefix("api/admin/notification")]
    public class AdminNotificationController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        [HttpGet]
        [Route("upcoming-birthdays-anniversaries")]
        public IHttpActionResult GetUpcomingBirthdaysAndAnniversaries()
        {
            var notifications = new List<NotificationDto>();

            // 🎂 Birthday Notifications (2 days before)
            var today = DateTime.Today;
            var twoDaysBefore = today.AddDays(2);
            var birthdays = db.PlatformCustomers
                .Where(c => c.DateOfBirth.HasValue &&
                            c.DateOfBirth.Value.Month == twoDaysBefore.Month &&
                            c.DateOfBirth.Value.Day == twoDaysBefore.Day)
                .ToList();

            foreach (var c in birthdays)
            {
                notifications.Add(new NotificationDto
                {
                    Category = "Birthday Notifications",
                    Title = $"Upcoming Birthday in 2 Days: {c.FullName}",
                    Description = $"{c.FullName}'s birthday is in 2 days. Take necessary actions.",
                    TimeStamp = twoDaysBefore,
                    Icon = "🎂",
                    ContactNumber = c.PhoneNumber,
                    StatusColor = "green"
                });
            }

            // 💍 Anniversary Notifications (2 days before)
            var anniversaries = db.PlatformCustomers
                .Where(c => c.AnniversaryDate.HasValue &&
                            c.AnniversaryDate.Value.Month == twoDaysBefore.Month &&
                            c.AnniversaryDate.Value.Day == twoDaysBefore.Day)
                .ToList();

            foreach (var c in anniversaries)
            {
                notifications.Add(new NotificationDto
                {
                    Category = "Anniversary Notifications",
                    Title = $"Upcoming Anniversary in 2 Days: {c.FullName}",
                    Description = $"{c.FullName}'s anniversary is in 2 days. Prepare special offers or events.",
                    TimeStamp = twoDaysBefore,
                    Icon = "💍",
                    ContactNumber = c.PhoneNumber,
                    StatusColor = "blue"
                });
            }
            // If no upcoming birthdays or anniversaries
            if (notifications.Count == 0)
            {
                return Ok(new { Message = "No upcoming birthday or anniversary reminders for the next 2 days." });
            }

            // Return the sorted notifications
            return Ok(notifications.OrderByDescending(n => n.TimeStamp));
        }
    }
}
