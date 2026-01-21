using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.Dtos
{
    public class NotificationDto
    {
        public string Category { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime TimeStamp { get; set; }
        public string Icon { get; set; }
        public string StatusColor { get; set; }

        public string ContactNumber { get; set; }
    }

}