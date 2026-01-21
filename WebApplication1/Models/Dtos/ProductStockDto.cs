using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplication1.Models.Dtos
{
    // Used for adjusting stock manually
    // Used for adjusting stock manually
    public class ProductStockDto
    {
        public int Quantity { get; set; }
        public string Operation { get; set; } // "Added" | "Used" | "Sale"
        public Guid? ReferenceId { get; set; }
        public string Notes { get; set; }
        public bool IsSale { get; set; }
        public decimal? SalePrice { get; set; }
    }
    // Used specifically for sales
    public class SaleDto
    {
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public Guid? ReferenceId { get; set; }   // optional link to invoice/order
        public string Notes { get; set; }
        public decimal SalePrice { get; set; }
    }



}