using Microsoft.EntityFrameworkCore;
using CarParkManager.Data;
using CarParkManager.DTOs;
using CarParkManager.Models;
using CarParkManager.Services;

namespace CarParkManager.Tests;

public class ParkingServiceTests
{

        private readonly ParkingContext _context;
        private readonly ParkingService _service;

        public ParkingServiceTests()
        {
            var options = new DbContextOptionsBuilder<ParkingContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ParkingContext(options);
            _context.Database.EnsureCreated();
            _service = new ParkingService(_context);
        }

        [Fact]
        public async Task ParkVehicle_WithValidRequest_ShouldParkSuccessfully()
        {
            // Arrange
            var request = new ParkVehicleRequest
            {
                VehicleReg = "ABC123",
                VehicleType = "Small"
            };

            // Act
            var result = await _service.ParkVehicleAsync(request);

            // Assert
            Xunit.Assert.Equal("ABC123", result.VehicleReg);
            Xunit.Assert.Equal(1, result.SpaceNumber); // Should get first available space
            Xunit.Assert.True(result.TimeIn <= DateTime.UtcNow);
        }

        [Fact]
        public async Task ParkVehicle_WithInvalidVehicleType_ShouldThrowArgumentException()
        {
            // Arrange
            var request = new ParkVehicleRequest
            {
                VehicleReg = "ABC123",
                VehicleType = "Invalid"
            };

            // Act & Assert
            await Xunit.Assert.ThrowsAsync<ArgumentException>(() => _service.ParkVehicleAsync(request));
        }

        [Fact]
        public async Task ParkVehicle_WhenAlreadyParked_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var request = new ParkVehicleRequest
            {
                VehicleReg = "ABC123",
                VehicleType = "Small"
            };

            await _service.ParkVehicleAsync(request);

            // Act & Assert
            await Xunit.Assert.ThrowsAsync<InvalidOperationException>(() => _service.ParkVehicleAsync(request));
        }

        [Fact]
        public async Task GetParkingStatus_WithNoVehicles_ShouldReturn100Available()
        {
            // Act
            var result = await _service.GetParkingStatusAsync();

            // Assert
            Xunit.Assert.Equal(100, result.AvailableSpaces);
            Xunit.Assert.Equal(0, result.OccupiedSpaces);
        }

        [Fact]
        public async Task GetParkingStatus_WithParkedVehicles_ShouldReturnCorrectCounts()
        {
            // Arrange
            await _service.ParkVehicleAsync(new ParkVehicleRequest { VehicleReg = "ABC123", VehicleType = "Small" });
            await _service.ParkVehicleAsync(new ParkVehicleRequest { VehicleReg = "DEF456", VehicleType = "Medium" });

            // Act
            var result = await _service.GetParkingStatusAsync();

            // Assert
            Xunit.Assert.Equal(98, result.AvailableSpaces);
            Xunit.Assert.Equal(2, result.OccupiedSpaces);
        }

        [Fact]
        public async Task ExitVehicle_WithValidRequest_ShouldExitSuccessfully()
        {
            // Arrange
            var parkRequest = new ParkVehicleRequest { VehicleReg = "ABC123", VehicleType = "Small" };
            var parkResult = await _service.ParkVehicleAsync(parkRequest);
            
            var exitRequest = new ExitVehicleRequest { VehicleReg = "ABC123" };

            // Act
            var result = await _service.ExitVehicleAsync(exitRequest);

            // Assert
            Xunit.Assert.Equal("ABC123", result.VehicleReg);
            Xunit.Assert.True(result.VehicleCharge >= 0);
            Xunit.Assert.Equal(parkResult.TimeIn, result.TimeIn);
            Xunit.Assert.True(result.TimeOut >= result.TimeIn);
        }

        [Fact]
        public async Task ExitVehicle_WithUnparkedVehicle_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var request = new ExitVehicleRequest { VehicleReg = "NOTPARKED" };

            // Act & Assert
            await Xunit.Assert.ThrowsAsync<InvalidOperationException>(() => _service.ExitVehicleAsync(request));
        }

        public void Dispose()
        {
            _context.Dispose();
        }
}
