using FleetManagement.Models;
using FleetManagement.Models.Identity;
using FleetManagement.Models.Support;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FleetManagement.Data
{
    public class FleetDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        public FleetDbContext(DbContextOptions<FleetDbContext> options) : base(options) { }

        public DbSet<Admin> Admins { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Driver> Drivers { get; set; }
        public DbSet<Manager> Managers { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<FuelLog> FuelLogs { get; set; }
        public DbSet<MaintenanceRequest> MaintenanceRequests { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Decimal Precision Fixes
            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalFare)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<FuelLog>()
                .Property(f => f.Liters)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<FuelLog>()
                .Property(f => f.Price)
                .HasColumnType("decimal(18,2)");

            // 2. Fix for "Multiple Cascade Paths" Error
            // We tell EF that deleting a Driver or Vehicle should NOT automatically delete the Booking.

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Driver)
                .WithMany() // Empty because Driver.cs doesn't have a Bookings collection
                .HasForeignKey(b => b.DriverID)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Vehicle)
                .WithMany() // Empty because Vehicle.cs doesn't have a Bookings collection
                .HasForeignKey(b => b.VehicleID)
                .OnDelete(DeleteBehavior.NoAction);

            // Also recommended: set NoAction for Customer if you still get the error
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Customer)
                .WithMany()
                .HasForeignKey(b => b.CustomerID)
                .OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<MaintenanceRequest>()
                .HasOne(m => m.Driver)
                .WithMany()
                .HasForeignKey(m => m.DriverID)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MaintenanceRequest>()
                .HasOne(m => m.Vehicle)
                .WithMany()
                .HasForeignKey(m => m.VehicleID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}