namespace InventoryManagementWeb.Models;

public class AnalyticsViewModel
{
    public decimal TotalSales { get; set; }
    public decimal TotalPurchases { get; set; }
    public decimal TotalProfit { get; set; }
    public decimal ProfitMargin { get; set; }
    public int FailedSalesCount { get; set; }
    public decimal LostRevenue { get; set; }
    public Product? BestProduct { get; set; }
    public Product? WorstProduct { get; set; }
    public List<Product> Products { get; set; } = new();
    public List<string> SimulationLogs { get; set; } = new();
    

    // Top 5 products by sales value
    public List<Product> TopProducts => Products
        .OrderByDescending(p => p.Quantity * p.Price)
        .Take(5)
        .ToList();

    // Low stock products
    public List<Product> LowStockProducts => Products
        .Where(p => p.Quantity <= p.ReorderLevel)
        .ToList();
}