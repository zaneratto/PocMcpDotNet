using Pedagio.Mcp.Server.Models;

namespace Pedagio.Mcp.Server.Services
{
    public class TollService : ITollService
    {
        private readonly List<Toll> _tolls = new();
        private readonly List<Transaction> _transactions = new();

        public TollService()
        {
            SeedSampleData();
        }

        public IEnumerable<Toll> GetAll() => _tolls;

        public IEnumerable<Toll> GetByRoad(string road)
        {
            return _tolls.Where(t => t.Road.Contains(road, StringComparison.InvariantCultureIgnoreCase));
        }

        public Toll? GetById(Guid id) => _tolls.FirstOrDefault(t => t.Id == id);

        public IEnumerable<Transaction> GetTransactions(Guid tollId)
        {
            return _transactions.Where(tx => tx.TollId == tollId);
        }

        public void SeedSampleData()
        {
            if (_tolls.Any()) return;

            var t1 = new Toll { Id = Guid.NewGuid(), Name = "Pedágio Joinville", Road = "BR-101", Location = "Joinville - km 32", Price = 9.50M };
            var t2 = new Toll { Id = Guid.NewGuid(), Name = "Pedágio Itajaí", Road = "BR-101", Location = "Itajaí - km 44", Price = 8.00M };
            var t3 = new Toll { Id = Guid.NewGuid(), Name = "Pedágio Curitiba Norte", Road = "BR-277", Location = "Curitiba - km 0", Price = 12.00M };

            _tolls.AddRange(new[] { t1, t2, t3 });

            _transactions.Add(new Transaction { Id = Guid.NewGuid(), TollId = t1.Id, Timestamp = DateTime.UtcNow.AddDays(-1), Paid = 9.50M, VehiclePlate = "ABC1D23" });
            _transactions.Add(new Transaction { Id = Guid.NewGuid(), TollId = t2.Id, Timestamp = DateTime.UtcNow.AddDays(-2), Paid = 8.00M, VehiclePlate = "XYZ9H88" });
        }
    }
}
