using Microsoft.AspNetCore.Mvc;
using InventoryManagementWeb.Models;
using System.Text;

namespace InventoryManagementWeb.Controllers;

public class InventoryController : Controller
{
    // ========================================
    // DATA STORAGE (In-memory for demo)
    // ========================================
    private static List<Product> _products = new List<Product>
    {
        new Product { Id = "1", Name = "Dell Laptop", Category = "Electronics", Quantity = 15, Price = 149999m, ReorderLevel = 5, LastUpdated = DateTime.Now },
        new Product { Id = "2", Name = "HP Mouse", Category = "Electronics", Quantity = 50, Price = 2499m, ReorderLevel = 20, LastUpdated = DateTime.Now },
        new Product { Id = "3", Name = "Mechanical Keyboard", Category = "Electronics", Quantity = 30, Price = 9999m, ReorderLevel = 15, LastUpdated = DateTime.Now },
        new Product { Id = "4", Name = "Samsung Monitor", Category = "Electronics", Quantity = 8, Price = 49999m, ReorderLevel = 5, LastUpdated = DateTime.Now },
        new Product { Id = "5", Name = "Office Chair", Category = "Furniture", Quantity = 12, Price = 24999m, ReorderLevel = 4, LastUpdated = DateTime.Now },
        new Product { Id = "6", Name = "Desk Lamp", Category = "Lighting", Quantity = 25, Price = 4999m, ReorderLevel = 10, LastUpdated = DateTime.Now },
        new Product { Id = "7", Name = "Notebook Pack", Category = "Stationery", Quantity = 100, Price = 499m, ReorderLevel = 30, LastUpdated = DateTime.Now },
        new Product { Id = "8", Name = "Pen Set", Category = "Stationery", Quantity = 75, Price = 999m, ReorderLevel = 25, LastUpdated = DateTime.Now }
    };

    private static List<string> _simulationLogs = new List<string>();
    private static Random _random = new Random();

    // ========================================
    // SECTION 1: DASHBOARD & REPORTS
    // ========================================

    // GET: /Inventory/Dashboard
    public IActionResult Dashboard()
    {
        var vm = new DashboardViewModel
        {
            TotalProducts = _products.Count,
            TotalUnits = _products.Sum(p => p.Quantity),
            TotalValue = _products.Sum(p => p.Quantity * p.Price),
            LowStockCount = _products.Count(p => p.Quantity <= p.ReorderLevel),
            Products = _products.OrderByDescending(p => p.LastUpdated).Take(5).ToList(),
            LowStockProducts = _products.Where(p => p.Quantity <= p.ReorderLevel).ToList()
        };
        return View(vm);
    }

    // GET: /Inventory/Products
    public IActionResult Products()
    {
        return View(_products);
    }

    // GET: /Inventory/Report
    public IActionResult Report()
    {
        return View(_products);
    }

    // ========================================
    // SECTION 2: PRODUCT MANAGEMENT
    // ========================================

    // GET: /Inventory/AddProduct
    [HttpGet]
    public IActionResult AddProduct()
    {
        return View();
    }

    // POST: /Inventory/AddProduct
    [HttpPost]
    public IActionResult AddProduct(Product product)
    {
        if (ModelState.IsValid)
        {
            product.Id = Guid.NewGuid().ToString();
            product.LastUpdated = DateTime.Now;
            _products.Add(product);
            TempData["Success"] = $"✅ {product.Name} added successfully!";
            return RedirectToAction("Products");
        }
        return View(product);
    }

    // POST: /Inventory/DeleteProduct/{id}
    public IActionResult DeleteProduct(string id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product != null)
        {
            _products.Remove(product);
            TempData["Success"] = $"🗑️ {product.Name} deleted successfully!";
        }
        return RedirectToAction("Products");
    }

    // POST: /Inventory/UpdateStock
    [HttpPost]
    public IActionResult UpdateStock(string id, int quantity, string action)
    {
        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product != null)
        {
            if (action == "add")
            {
                product.Quantity += quantity;
                TempData["Success"] = $"📦 Added {quantity} units to {product.Name}";
            }
            else if (action == "remove" && product.Quantity >= quantity)
            {
                product.Quantity -= quantity;
                TempData["Success"] = $"🛒 Removed {quantity} units from {product.Name}";
            }
            product.LastUpdated = DateTime.Now;
        }
        return RedirectToAction("Products");
    }

    // POST: /Inventory/QuickRestock
    [HttpPost]
    public IActionResult QuickRestock(string id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product != null)
        {
            int restockQty = product.ReorderLevel * 2;
            product.Quantity += restockQty;
            product.LastUpdated = DateTime.Now;
            return Json(new { success = true, message = $"Added {restockQty} units to {product.Name}" });
        }
        return Json(new { success = false, message = "Product not found" });
    }

    // ========================================
    // SECTION 3: SIMULATION ENGINE
    // ========================================

    // GET: /Inventory/Simulation
    public IActionResult Simulation()
    {
        ViewBag.Logs = _simulationLogs;
        ViewBag.TotalProducts = _products.Count;
        ViewBag.TotalUnits = _products.Sum(p => p.Quantity);
        ViewBag.TotalValue = _products.Sum(p => p.Quantity * p.Price).ToString("N0");
        return View();
    }

    // POST: /Inventory/RunSingleDaySimulation
    [HttpPost]
    public IActionResult RunSingleDaySimulation()
    {
        _simulationLogs.Clear();
        AddLog("--- SIMULATION STARTED ---");
        AddLog($"📅 Running SINGLE DAY simulation at {DateTime.Now:HH:mm:ss}");

        // More sales, fewer purchases
        RunSalesSimulation(8, 20, 5, 15);      // More sales
        RunPurchasesSimulation(2, 5, 5, 12);    // Fewer purchases

        CheckLowStockAlerts();

        AddLog("\n--- SIMULATION COMPLETED ---");
        AddLog($"📊 Total Products: {_products.Count}");
        AddLog($"📦 Total Units: {_products.Sum(p => p.Quantity)}");
        AddLog($"💰 Total Value: Rs. {_products.Sum(p => p.Quantity * p.Price):N2}");

        TempData["Success"] = "✅ Single day simulation completed!";
        return RedirectToAction("Simulation");
    }


    // POST: /Inventory/RunMultiDaySimulation
    [HttpPost]
    public IActionResult RunMultiDaySimulation(int days = 7)
    {
        _simulationLogs.Clear();
        AddLog("--- MULTI-DAY SIMULATION STARTED ---");
        AddLog($"📅 Running {days} days simulation");

        decimal totalSales = 0;
        decimal totalPurchases = 0;

        for (int day = 1; day <= days; day++)
        {
            AddLog($"\n{new string('=', 50)}");
            AddLog($"📆 DAY {day} - {DateTime.Now.AddDays(day):dddd, MMMM dd}");
            AddLog($"{new string('=', 50)}");

            // Balanced daily operations
            decimal daySales = RunSalesSimulation(8, 20, 5, 15);    // More sales
            decimal dayPurchases = RunPurchasesSimulation(2, 5, 5, 12);  // Fewer purchases
            totalSales += daySales;
            totalPurchases += dayPurchases;

            AddLog($"\n📈 Day {day} Net Change: Rs. {(daySales - dayPurchases):N2}");

            // Auto restock (reduced)
            AutoRestockLowItems();
        }

        // Final summary
        decimal netProfit = totalSales - totalPurchases;
        string profitStatus = netProfit >= 0 ? "PROFIT ✅" : "LOSS ❌";

        AddLog($"\n{new string('=', 60)}");
        AddLog($"📊 FINAL SUMMARY ({days} Days)");
        AddLog($"{new string('=', 60)}");
        AddLog($"💰 Total Sales: Rs. {totalSales:N2}");
        AddLog($"📦 Total Purchases: Rs. {totalPurchases:N2}");
        AddLog($"📈 Net {profitStatus}: Rs. {netProfit:N2}");
        AddLog($"📦 Final Inventory Value: Rs. {_products.Sum(p => p.Quantity * p.Price):N2}");

        if (netProfit >= 0)
        {
            AddLog($"\n🎉 Great! Business is profitable!");
        }
        else
        {
            AddLog($"\n⚠️ Tip: Try reducing purchases or increasing prices");
        }

        CheckLowStockAlerts();

        TempData["Success"] = $"✅ {days} days simulation completed!";
        return RedirectToAction("Simulation");
    }

    // POST: /Inventory/ResetSimulation
    [HttpPost]
    public IActionResult ResetSimulation()
    {
        // Reset products
        _products.Clear();
        _products = new List<Product>
        {
            new Product { Id = "1", Name = "Dell Laptop", Category = "Electronics", Quantity = 15, Price = 149999m, ReorderLevel = 5, LastUpdated = DateTime.Now },
            new Product { Id = "2", Name = "HP Mouse", Category = "Electronics", Quantity = 50, Price = 2499m, ReorderLevel = 20, LastUpdated = DateTime.Now },
            new Product { Id = "3", Name = "Mechanical Keyboard", Category = "Electronics", Quantity = 30, Price = 9999m, ReorderLevel = 15, LastUpdated = DateTime.Now },
            new Product { Id = "4", Name = "Samsung Monitor", Category = "Electronics", Quantity = 8, Price = 49999m, ReorderLevel = 5, LastUpdated = DateTime.Now },
            new Product { Id = "5", Name = "Office Chair", Category = "Furniture", Quantity = 12, Price = 24999m, ReorderLevel = 4, LastUpdated = DateTime.Now },
            new Product { Id = "6", Name = "Desk Lamp", Category = "Lighting", Quantity = 25, Price = 4999m, ReorderLevel = 10, LastUpdated = DateTime.Now },
            new Product { Id = "7", Name = "Notebook Pack", Category = "Stationery", Quantity = 100, Price = 499m, ReorderLevel = 30, LastUpdated = DateTime.Now },
            new Product { Id = "8", Name = "Pen Set", Category = "Stationery", Quantity = 75, Price = 999m, ReorderLevel = 25, LastUpdated = DateTime.Now }
        };

        _simulationLogs.Clear();
        AddLog("🔄 Inventory has been reset to original state.");
        TempData["Success"] = "✅ Inventory reset successfully!";
        return RedirectToAction("Simulation");
    }

    // ========================================
    // SECTION 4: EXPORT & UTILITIES
    // ========================================

    // GET: /Inventory/ExportCSV
    public IActionResult ExportCSV()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Product Name,Category,Quantity,Price (PKR),Total Value (PKR),Status,Last Updated");

        foreach (var product in _products)
        {
            string status = product.Quantity <= product.ReorderLevel ? "Low Stock" : "Good";
            sb.AppendLine($"\"{product.Name}\",{product.Category},{product.Quantity},{product.Price},{product.Quantity * product.Price},{status},{product.LastUpdated:yyyy-MM-dd HH:mm}");
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }

    // ========================================
    // PRIVATE HELPER METHODS
    // ========================================

    // GET: /Inventory/Analytics
    // GET: /Inventory/Analytics
    public IActionResult Analytics()
    {
        // Calculate from simulation logs
        decimal totalSales = ExtractTotalSalesFromLogs();
        decimal totalPurchases = ExtractTotalPurchasesFromLogs();
        decimal totalProfit = totalSales - totalPurchases;

        // Calculate failed sales count
        int failedSalesCount = _simulationLogs.Count(l => l.Contains("Failed"));
        decimal lostRevenue = failedSalesCount * 5000m; // Approximate

        // Find best and worst products
        var productsWithValue = _products.Select(p => new
        {
            Product = p,
            Value = p.Quantity * p.Price
        }).ToList();

        var bestProduct = productsWithValue.OrderByDescending(x => x.Value).FirstOrDefault()?.Product;
        var worstProduct = productsWithValue.OrderBy(x => x.Value).FirstOrDefault()?.Product;

        var analytics = new AnalyticsViewModel
        {
            TotalSales = totalSales,
            TotalPurchases = totalPurchases,
            TotalProfit = totalProfit,
            FailedSalesCount = failedSalesCount,
            LostRevenue = lostRevenue,
            BestProduct = bestProduct,
            WorstProduct = worstProduct,
            Products = _products,
            SimulationLogs = _simulationLogs
        };

        analytics.ProfitMargin = analytics.TotalSales > 0 ?
            (analytics.TotalProfit / analytics.TotalSales) * 100 : 0;

        return View(analytics);
    }

    private decimal ExtractTotalSalesFromLogs()
    {
        decimal total = 0;
        foreach (var log in _simulationLogs)
        {
            // Look for "Total Sales: Rs. X,XXX,XXX.00" in final summary
            if (log.Contains("Total Sales:"))
            {
                var parts = log.Split("Rs.");
                if (parts.Length > 1)
                {
                    string amountStr = parts[1].Trim().Replace(",", "").Split(" ")[0];
                    decimal.TryParse(amountStr, out decimal amount);
                    total = amount; // Final summary mein sirf ek baar aata hai
                }
            }
        }
        return total;
    }

    private decimal GetOriginalStockValue()
    {
        // Calculate original stock value (before any simulation)
        var originalProducts = new List<Product>
    {
        new Product { Name = "Dell Laptop", Quantity = 15, Price = 149999m },
        new Product { Name = "Samsung Monitor", Quantity = 8, Price = 49999m },
        new Product { Name = "Office Chair", Quantity = 12, Price = 24999m },
        new Product { Name = "Mechanical Keyboard", Quantity = 30, Price = 9999m },
        new Product { Name = "HP Mouse", Quantity = 50, Price = 2499m },
        new Product { Name = "Desk Lamp", Quantity = 25, Price = 4999m },
        new Product { Name = "Pen Set", Quantity = 75, Price = 999m },
        new Product { Name = "Notebook Pack", Quantity = 100, Price = 499m }
    };

        return originalProducts.Sum(p => p.Quantity * p.Price);
    }

    private decimal ExtractPurchaseAmount(string log)
    {
        // Simple extraction logic
        if (log.Contains("Purchase") && log.Contains("Rs."))
        {
            var parts = log.Split("Rs.");
            if (parts.Length > 1)
            {
                decimal.TryParse(parts[1].Trim().Split(" ")[0], out decimal amount);
                return amount;
            }
        }
        return 0;
    }

    private void AddLog(string message)
    {
        _simulationLogs.Add(message);
    }

    private decimal RunPurchasesSimulation(int minTransactions, int maxTransactions, int minQty, int maxQty)
    {
        // OLD: Purchases 10-30 units
        // NEW: Purchases 5-15 units (kam purchases)

        int purchaseCount = _random.Next(minTransactions, maxTransactions);
        AddLog($"\n📦 PURCHASES ({purchaseCount} transactions):");

        decimal totalPurchases = 0;

        for (int i = 0; i < purchaseCount && _products.Any(); i++)
        {
            var product = _products[_random.Next(_products.Count)];
            int quantity = _random.Next(minQty, maxQty);
            decimal amount = quantity * product.Price;

            product.Quantity += quantity;
            product.LastUpdated = DateTime.Now;
            totalPurchases += amount;
            AddLog($"   Purchase #{i + 1}: +{quantity} x {product.Name} = Rs. {amount:N2}");
        }

        AddLog($"   📊 Total Purchases: Rs. {totalPurchases:N2}");
        return totalPurchases;
    }

    private void AutoRestockLowItems()
    {
        // OLD: Restock = ReorderLevel * 2 (zyada)
        // NEW: Restock = ReorderLevel only (kam)

        var lowStock = _products.Where(p => p.Quantity <= p.ReorderLevel).ToList();
        if (lowStock.Any())
        {
            AddLog($"\n🔄 AUTO-RESTOCK:");
            foreach (var product in lowStock)
            {
                int restockQty = product.ReorderLevel; // Changed from *2 to just ReorderLevel
                product.Quantity += restockQty;
                AddLog($"   • {product.Name}: +{restockQty} units (was {product.Quantity - restockQty})");
            }
        }
    }

    private void CheckLowStockAlerts()
    {
        var lowStock = _products.Where(p => p.Quantity <= p.ReorderLevel).ToList();
        if (lowStock.Any())
        {
            AddLog($"\n⚠️ LOW STOCK ALERTS:");
            foreach (var product in lowStock)
            {
                AddLog($"   • {product.Name}: Only {product.Quantity} units left! (Reorder at {product.ReorderLevel})");
            }
        }
        else
        {
            AddLog($"\n✅ All stock levels are healthy!");
        }
    }

    private decimal RunSalesSimulation(int minTransactions, int maxTransactions, int minQty, int maxQty)
    {
        // OLD: Sales 1-5 units
        // NEW: Sales 2-10 units (zyada sales)

        int salesCount = _random.Next(minTransactions, maxTransactions);
        AddLog($"\n🛒 SALES ({salesCount} transactions):");

        decimal totalSales = 0;

        for (int i = 0; i < salesCount && _products.Any(); i++)
        {
            var product = _products[_random.Next(_products.Count)];
            int quantity = _random.Next(minQty, maxQty);

            if (product.Quantity >= quantity)
            {
                decimal amount = quantity * product.Price;
                product.Quantity -= quantity;
                product.LastUpdated = DateTime.Now;
                totalSales += amount;
                AddLog($"   Sale #{i + 1}: {quantity} x {product.Name} = Rs. {amount:N2}");
            }
            else
            {
                AddLog($"   ❌ Sale #{i + 1}: Failed - Not enough {product.Name} (Only {product.Quantity} left)");
            }
        }

        AddLog($"   📊 Total Sales: Rs. {totalSales:N2}");
        return totalSales;
    }

    private decimal ExtractTotalPurchasesFromLogs()
    {
        decimal total = 0;
        foreach (var log in _simulationLogs)
        {
            // Look for "Total Purchases: Rs. X,XXX,XXX.00" in final summary
            if (log.Contains("Total Purchases:"))
            {
                var parts = log.Split("Rs.");
                if (parts.Length > 1)
                {
                    string amountStr = parts[1].Trim().Replace(",", "").Split(" ")[0];
                    decimal.TryParse(amountStr, out decimal amount);
                    total = amount; // Final summary mein sirf ek baar aata hai
                }
            }
        }
        return total;
    }

    private int ExtractFailedSalesCount()
    {
        return _simulationLogs.Count(l => l.Contains("Failed"));
    }
}