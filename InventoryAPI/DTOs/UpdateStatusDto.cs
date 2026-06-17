namespace InventoryAPI.DTOs
{
    public class UpdateStatusDto
    {
        public int IdUser { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
