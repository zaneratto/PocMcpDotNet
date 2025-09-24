namespace Pedagio.Mcp.Server.Models
{
    public class Transaction
    {
        public Guid Id { get; set; }
        public Guid TollId { get; set; }
        public DateTime Timestamp { get; set; }
        public decimal Paid { get; set; }
        public string VehiclePlate { get; set; } = string.Empty;
    }
}
