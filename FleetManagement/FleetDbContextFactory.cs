using FleetManagement.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FleetManagement
{
    public class FleetDbContextFactory : IDesignTimeDbContextFactory<FleetDbContext>
    {
        public FleetDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<FleetDbContext>();
            // This points directly to the LocalDB you just started in the CMD
            optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FleetManagementDB;Trusted_Connection=True;TrustServerCertificate=True");

            return new FleetDbContext(optionsBuilder.Options);
        }
    }
}