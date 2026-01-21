using System;
using System.Linq;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;

namespace WebApplication1.Controllers
{
    [RoutePrefix("api/Product")]
    public class ProductController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        // ========================
        // GET: All Products (with current stock)
        // ========================
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetProducts()
        {
            var products = db.Products
                .Select(p => new ProductReadDto
                {
                    ProductId = p.ProductId,
                    SalonId = p.SalonId,
                    Name = p.Name,
                    Category = p.Category,
                    Type = p.Type,
                    Unit = p.Unit,
                    Price = p.Price,
                    SupplierName = p.SupplierName,
                    CompanyName = p.CompanyName,
                    ExpiryDate = p.ExpiryDate,
                    IsActive = p.IsActive,
                    Stock = db.ProductStocks
                              .Where(s => s.ProductId == p.ProductId)
                              .Sum(s => (int?)s.Quantity) ?? 0
                }).ToList();

            return Ok(products);
        }

        // ========================
        // GET: Single Product by Id
        // ========================
        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetProduct(Guid id)
        {
            var product = db.Products
                .Where(p => p.ProductId == id)
                .Select(p => new ProductReadDto
                {
                    ProductId = p.ProductId,
                    SalonId = p.SalonId,
                    Name = p.Name,
                    Category = p.Category,
                    Type = p.Type,
                    Unit = p.Unit,
                    Price = p.Price,
                    SupplierName = p.SupplierName,
                    CompanyName = p.CompanyName,
                    ExpiryDate = p.ExpiryDate,
                    IsActive = p.IsActive,
                    Stock = db.ProductStocks
                              .Where(s => s.ProductId == p.ProductId)
                              .Sum(s => (int?)s.Quantity) ?? 0
                })
                .FirstOrDefault();

            if (product == null) return NotFound();
            return Ok(product);
        }

        // ========================
        // POST: Create Product
        // ========================
        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateProduct([FromBody] ProductDto input)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var product = new Product
            {
                ProductId = Guid.NewGuid(),
                SalonId = input.SalonId,
                Name = input.Name,
                Category = input.Category,
                Type = input.Type,
                Unit = input.Unit,
                Price = input.Price,
                SupplierName = input.SupplierName,
                CompanyName = input.CompanyName,
                ExpiryDate = input.ExpiryDate,
                IsActive = true
            };

            db.Products.Add(product);
            db.SaveChanges();

            if (input.InitialStock > 0)
            {
                var stockEntry = new ProductStock
                {
                    ProductId = product.ProductId,
                    Quantity = input.InitialStock,
                    Operation = "Added",
                    UpdatedAt = DateTime.Now,
                    Notes = "Initial stock"
                };

                db.ProductStocks.Add(stockEntry);
                db.SaveChanges();
            }

            return Ok(new { message = "Product created successfully", product.ProductId });
        }

        // ========================
        // PUT: Update Product
        // ========================
        [HttpPut]
        [Route("{id:guid}")]
        public IHttpActionResult UpdateProduct(Guid id, [FromBody] ProductDto input)
        {
            var existing = db.Products.Find(id);
            if (existing == null) return NotFound();

            // Update product details
            existing.Name = input.Name;
            existing.Category = input.Category;
            existing.Type = input.Type;
            existing.Unit = input.Unit;
            existing.Price = input.Price;
            existing.SupplierName = input.SupplierName;
            existing.CompanyName = input.CompanyName;
            existing.ExpiryDate = input.ExpiryDate;

            db.SaveChanges();

            // ===== Proper Stock Replacement =====
            if (input.InitialStock >= 0) // Allow 0 stock
            {
                int currentStock = db.ProductStocks
                                     .Where(s => s.ProductId == existing.ProductId)
                                     .Sum(s => (int?)s.Quantity) ?? 0;

                int adjustment = input.InitialStock - currentStock; // new - old

                if (adjustment != 0) // only add entry if stock changed
                {
                    var stockEntry = new ProductStock
                    {
                        ProductId = existing.ProductId,
                        Quantity = adjustment, // can be negative
                        Operation = "Adjusted",
                        UpdatedAt = DateTime.Now,
                        Notes = "Stock updated via product edit"
                    };

                    db.ProductStocks.Add(stockEntry);
                    db.SaveChanges();
                }
            }

            return Ok(new { message = "Product updated successfully" });
        }

        // ========================
        // DELETE: Remove Product
        // ========================
        [HttpDelete]
        [Route("{id:guid}")]
        public IHttpActionResult DeleteProduct(Guid id)
        {
            var product = db.Products.Find(id);
            if (product == null) return NotFound();

            db.Products.Remove(product);
            db.SaveChanges();

            return Ok(new { message = "Product deleted successfully" });
        }

        // ========================
        // POST: Adjust Stock (manual add/remove)
        // ========================
        [HttpPost]
        [Route("{id:guid}/stock")]
        public IHttpActionResult AdjustStock(Guid id, [FromBody] ProductStockDto dto)
        {
            var product = db.Products.Find(id);
            if (product == null) return NotFound();

            int qty = dto.Quantity;
            if (dto.Operation == "Used" || dto.Operation == "Sale")
            {
                qty = -Math.Abs(qty); // OUT adjustment is negative
            }

            var stockEntry = new ProductStock
            {
                ProductId = id,
                Quantity = qty,
                Operation = dto.Operation,
                UpdatedAt = DateTime.Now,
                Notes = dto.Notes,
                IsSale = dto.IsSale,
                SalePrice = dto.SalePrice
            };

            db.ProductStocks.Add(stockEntry);
            db.SaveChanges();

            return Ok(new { message = "Stock updated successfully" });
        }

        // ========================
        // POST: Record Sale
        // ========================
        [HttpPost]
        [Route("sale")]
        public IHttpActionResult RecordSale([FromBody] SaleDto dto)
        {
            var product = db.Products.Find(dto.ProductId);
            if (product == null) return NotFound();

            var stockEntry = new ProductStock
            {
                ProductId = dto.ProductId,
                Quantity = -Math.Abs(dto.Quantity),  // negative = stock out
                UpdatedAt = DateTime.Now,
                Operation = "Sale",
                ReferenceId = dto.ReferenceId,
                Notes = dto.Notes,
                IsSale = true,
                SalePrice = dto.SalePrice
            };

            db.ProductStocks.Add(stockEntry);
            db.SaveChanges();

            return Ok(new { Message = "Sale recorded successfully and stock updated" });
        }

        // ========================
        // GET: Stock History
        // ========================
        [HttpGet]
        [Route("stock-history")]
        public IHttpActionResult GetStockHistory()
        {
            var history = db.ProductStocks
                .OrderByDescending(s => s.UpdatedAt)
                .Select(s => new
                {
                    s.Id,
                    s.ProductId,
                    ProductName = s.Product.Name,
                    s.Quantity,
                    s.Operation,
                    s.UpdatedAt,
                    s.Notes,
                    s.IsSale,
                    s.SalePrice
                })
                .ToList();

            return Ok(history);
        }
    }
}