using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using CarParkManager.Models;
using CarParkManager.Services;
using CarParkManager.Interfaces;

namespace CarParkManager.Tests;

public class ParkingLoggerTests
{
    private readonly ParkingLoggerService _logger;
    private readonly Mock<ILogger<ParkingLoggerService>> _mockLogger;

    public ParkingLoggerTests()
    {
        _mockLogger = new Mock<ILogger<ParkingLoggerService>>();
        _logger = new ParkingLoggerService(_mockLogger.Object);
    }

    [Fact]
    public async Task LogParkingEventAsync_ShouldLogWithCorrectFormat()
    {
        // Arrange
        var vehicleReg = "ABC123";
        var eventType = "VehicleParked";
        var data = new { SpaceNumber = 1, VehicleType = "Small" };

        // Act
        await _logger.LogParkingEventAsync(eventType, vehicleReg, data);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Parking Event: VehicleParked for ABC123")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task LogVehicleParkedAsync_ExtensionMethod_ShouldLogCorrectly()
    {
        // Arrange
        var vehicleReg = "TEST001";
        var vehicleType = VehicleType.Medium;
        var spaceNumber = 5;

        // Act
        await _logger.LogVehicleParkedAsync(vehicleReg, vehicleType, spaceNumber);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("VehicleParked") && v.ToString()!.Contains("TEST001")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void StartOperation_ShouldReturnCorrelationId()
    {
        // Arrange
        var operationName = "TestOperation";

        // Act
        var correlationId = _logger.StartOperation(operationName);

        // Assert
        Assert.NotNull(correlationId);
        Assert.StartsWith("op_", correlationId);
    }

    [Fact]
    public async Task CompleteOperationAsync_ShouldLogPerformanceAndCompletion()
    {
        // Arrange
        var operationName = "TestOperation";
        var correlationId = _logger.StartOperation(operationName);
        
        // Wait a bit to get measurable duration
        await Task.Delay(10);

        // Act
        await _logger.CompleteOperationAsync(correlationId, true, new { Result = "Success" });

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Performance:")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Completed TestOperation")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}