namespace InventoryAPI.DTOs
{
    public class BatchImportResult
    {
        public int Total { get; set; }
        public int Created { get; set; }
        public int Failed { get; set; }
        public List<ImportError> Errors { get; set; } = new();
        public string EntityType { get; set; } = string.Empty;
        public int BatchNumber { get; set; }
        public int TotalBatches { get; set; }
    }

    public class ImportError
    {
        public int Row { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class BatchImportRequest<T>
    {
        public int BatchNumber { get; set; }
        public int TotalBatches { get; set; }
        public List<T> Items { get; set; } = new();
    }

    public class ProductImportItem
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal CostPrice { get; set; }
        public int Stock { get; set; }
        public int MinStock { get; set; } = 3;
    }

    public class ServiceImportItem
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal CostOfMaterials { get; set; }
        public int DurationMinutes { get; set; }
        public int MaxConcurrentClients { get; set; } = 1;
    }
}
