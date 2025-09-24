using Pedagio.Mcp.Server.Models;

namespace Pedagio.Mcp.Server.Services
{
    public interface ITollService
    {
        IEnumerable<Toll> GetAll();
        IEnumerable<Toll> GetByRoad(string road);
        Toll? GetById(Guid id);
        IEnumerable<Transaction> GetTransactions(Guid tollId);
        void SeedSampleData();
    }
}
