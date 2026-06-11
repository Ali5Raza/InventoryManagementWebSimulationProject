namespace InventoryManagementWeb.Models;

public class Product
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.Now;
}

public class DashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalUnits { get; set; }
    public decimal TotalValue { get; set; }
    public int LowStockCount { get; set; }
    public List<Product> Products { get; set; } = new();
    public List<Product> LowStockProducts { get; set; } = new();
}