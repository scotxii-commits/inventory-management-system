using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Inventory Management System (self-made demo).
// Products, stock in/out, low-stock alerts, JSON persistence,
// sales/stock reports with LINQ. Run with --self-test for assertions.
namespace InventoryManagementSystem
{
    public class Product
    {
        public string Sku { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public int Stock { get; set; }
        public int ReorderLevel { get; set; }
    }

    public class Sale
    {
        public string Sku { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal Revenue => Quantity * UnitPrice;
        public decimal Profit => Quantity * (UnitPrice - UnitCost);
    }

    public class InventoryState
    {
        public List<Product> Products { get; set; } = new List<Product>();
        public List<Sale> Sales { get; set; } = new List<Sale>();
    }

    public class InventoryService
    {
        private readonly InventoryState _state;

        public InventoryService(InventoryState state) => _state = state;
        public IReadOnlyList<Product> Products => _state.Products;
        public IReadOnlyList<Sale> Sales => _state.Sales;

        public void AddProduct(Product product)
        {
            if (_state.Products.Any(p => p.Sku == product.Sku))
                throw new InvalidOperationException($"SKU {product.Sku} already exists.");
            _state.Products.Add(product);
        }

        private Product Find(string sku) =>
            _state.Products.FirstOrDefault(p => p.Sku == sku)
            ?? throw new KeyNotFoundException($"Unknown SKU: {sku}");

        public void StockIn(string sku, int quantity)
        {
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            Find(sku).Stock += quantity;
        }

        public Sale Sell(string sku, int quantity)
        {
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            var product = Find(sku);
            if (product.Stock < quantity)
                throw new InvalidOperationException(
                    $"Insufficient stock for {sku}: have {product.Stock}, asked {quantity}.");
            product.Stock -= quantity;
            var sale = new Sale
            {
                Sku = sku,
                Quantity = quantity,
                UnitPrice = product.Price,
                UnitCost = product.Cost,
            };
            _state.Sales.Add(sale);
            return sale;
        }

        // ---- Reports (LINQ) ----
        public List<Product> LowStock() =>
            _state.Products.Where(p => p.Stock <= p.ReorderLevel)
                           .OrderBy(p => p.Stock).ToList();

        public int TotalUnits() => _state.Products.Sum(p => p.Stock);
        public decimal RetailValue() => _state.Products.Sum(p => p.Stock * p.Price);
        public decimal CostValue() => _state.Products.Sum(p => p.Stock * p.Cost);
        public decimal TotalRevenue() => _state.Sales.Sum(s => s.Revenue);
        public decimal TotalProfit() => _state.Sales.Sum(s => s.Profit);

        public (string Sku, int Units) TopSeller()
        {
            var top = _state.Sales.GroupBy(s => s.Sku)
                .Select(g => (Sku: g.Key, Units: g.Sum(s => s.Quantity)))
                .OrderByDescending(x => x.Units)
                .FirstOrDefault();
            return top;
        }

        // ---- JSON persistence ----
        public void Save(string path)
        {
            var json = JsonSerializer.Serialize(_state,
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        public static InventoryService Load(string path)
        {
            var json = File.ReadAllText(path);
            var state = JsonSerializer.Deserialize<InventoryState>(json)
                        ?? new InventoryState();
            return new InventoryService(state);
        }
    }

    internal static class Program
    {
        private static InventoryService DemoData()
        {
            var service = new InventoryService(new InventoryState());
            service.AddProduct(new Product { Sku = "COF-1KG", Name = "Coffee Beans 1kg",
                Price = 12.50m, Cost = 8.00m, Stock = 40, ReorderLevel = 10 });
            service.AddProduct(new Product { Sku = "TEA-250", Name = "Green Tea 250g",
                Price = 7.25m, Cost = 4.00m, Stock = 8, ReorderLevel = 10 });
            service.AddProduct(new Product { Sku = "OIL-1L", Name = "Olive Oil 1L",
                Price = 11.00m, Cost = 7.50m, Stock = 25, ReorderLevel = 5 });
            service.AddProduct(new Product { Sku = "HON-350", Name = "Honey Jar 350g",
                Price = 9.50m, Cost = 6.00m, Stock = 5, ReorderLevel = 6 });
            return service;
        }

        private static int Main(string[] args)
        {
            if (args.Contains("--self-test")) return SelfTest();

            var service = DemoData();
            service.StockIn("TEA-250", 20);
            service.Sell("COF-1KG", 6);
            service.Sell("HON-350", 2);
            try { service.Sell("OIL-1L", 30); }
            catch (InvalidOperationException ex) { Console.WriteLine($"Rejected: {ex.Message}"); }

            Console.WriteLine("=== Inventory Report ===");
            foreach (var p in service.Products.OrderBy(p => p.Sku))
                Console.WriteLine($"{p.Sku,-8} {p.Name,-18} stock {p.Stock,3}  price {p.Price:0.00}");
            Console.WriteLine($"Total units:   {service.TotalUnits()}");
            Console.WriteLine($"Retail value:  {service.RetailValue():0.00}");
            Console.WriteLine($"Cost value:    {service.CostValue():0.00}");
            Console.WriteLine($"Sales revenue: {service.TotalRevenue():0.00}");
            Console.WriteLine($"Sales profit:  {service.TotalProfit():0.00}");
            var top = service.TopSeller();
            Console.WriteLine($"Top seller:    {top.Sku} ({top.Units} units)");
            Console.WriteLine("Low-stock alerts:");
            foreach (var p in service.LowStock())
                Console.WriteLine($"  ! {p.Sku} {p.Name}: {p.Stock} left (reorder at {p.ReorderLevel})");

            service.Save("inventory.json");
            Console.WriteLine("Saved inventory.json");
            return 0;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("ASSERT FAILED: " + message);
            Console.WriteLine("PASS: " + message);
        }

        private static int SelfTest()
        {
            var service = DemoData();
            service.StockIn("TEA-250", 20);
            Assert(service.Products.First(p => p.Sku == "TEA-250").Stock == 28,
                   "stock-in adds quantity");
            service.Sell("COF-1KG", 6);
            service.Sell("HON-350", 2);
            Assert(service.TotalUnits() == 90, "total units = 90");
            Assert(service.RetailValue() == 931.50m, "retail value = 931.50");
            Assert(service.CostValue() == 589.50m, "cost value = 589.50");
            Assert(service.TotalRevenue() == 94.00m, "revenue = 75 + 19 = 94.00");
            Assert(service.TotalProfit() == 34.00m, "profit = 27 + 7 = 34.00");
            Assert(service.TopSeller().Sku == "COF-1KG", "top seller is coffee");
            var low = service.LowStock();
            Assert(low.Count == 1 && low[0].Sku == "HON-350", "only honey is low stock");

            bool rejected = false;
            try { service.Sell("OIL-1L", 30); }
            catch (InvalidOperationException) { rejected = true; }
            Assert(rejected, "overselling is rejected");

            string tmp = Path.Combine(Path.GetTempPath(), "inventory-selftest.json");
            service.Save(tmp);
            var loaded = InventoryService.Load(tmp);
            Assert(loaded.TotalUnits() == 90 && loaded.Sales.Count == 2,
                   "JSON save/load round-trip");
            File.Delete(tmp);

            Console.WriteLine("ALL SELF-TESTS PASSED");
            return 0;
        }
    }
}
