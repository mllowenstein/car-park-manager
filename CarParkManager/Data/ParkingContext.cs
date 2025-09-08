using Microsoft.EntityFrameworkCore;
using CarParkManager.Models;

namespace CarParkManager.Data
{
    public class ParkingContext : DbContext
    {
        public ParkingContext(DbContextOptions<ParkingContext> options) : base(options)
        {
        }

        public DbSet<ParkingSpace> ParkingSpaces { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ParkingSpace>(entity =>
            {
                entity.HasKey(e => e.SpaceNumber);
                entity.Property(e => e.VehicleType).HasConversion<string>();
            });

            // Seed data - 100 parking spaces
            var spaces = new List<ParkingSpace>();
            for (int i = 1; i <= 100; i++)
            {
                spaces.Add(new ParkingSpace
                {
                    SpaceNumber = i,
                    IsOccupied = false
                });
            }

            modelBuilder.Entity<ParkingSpace>().HasData(spaces);
        }
    }
}