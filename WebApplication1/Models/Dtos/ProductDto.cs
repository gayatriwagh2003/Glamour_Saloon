using System;

namespace WebApplication1.Models.Dtos
{
    // Used for Create/Update Product
    public class ProductDto
    {
        public Guid SalonId { get; set; } // 🔹 Changed from Guid → int
        public string Name { get; set; }
        public string Category { get; set; }
        public string Type { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        public string ProductCode { get; set; }
        public string SupplierName { get; set; }
        public string CompanyName { get; set; }
        public DateTime? ExpiryDate { get; set; }

        // ✅ New field for initial stock when adding product
        public int InitialStock { get; set; } = 0;
    }


    // Used for returning Product data with stock
    public class ProductReadDto
    {
        public Guid ProductId { get; set; }   // Product primary key still Guid
        public Guid SalonId { get; set; }     // 🔹 Changed to int
        public string Name { get; set; }
        public string Category { get; set; }
        public string Type { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        public string ProductCode { get; set; }
        public string SupplierName { get; set; }
        public string CompanyName { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsActive { get; set; }

        // ✅ Current stock (calculated from ProductStock table)
        public int Stock { get; set; }
    }


}