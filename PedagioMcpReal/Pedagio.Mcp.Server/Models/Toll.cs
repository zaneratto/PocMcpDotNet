namespace Pedagio.Mcp.Server.Models
{
    public class Toll
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Road { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
