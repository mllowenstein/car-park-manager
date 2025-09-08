using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using CarParkManager.DTOs;
using CarParkManager.Models;
using CarParkManager.Services;
using CarParkManager.Controllers;
using Xunit;
using Assert = Xunit.Assert;

namespace CarParkManager.Tests;

public class ParkingControllerTests {
    private readonly ParkingController _controller;
    private readonly Mock<IParkingService> _mockParkingService;
    private readonly Mock<ILogger<ParkingController>>  _mockLogger;
    
    public ParkingControllerTests() {
        this._mockParkingService = new Mock<IParkingService>();
        this._mockLogger = new Mock<ILogger<ParkingController>>();
        this._controller = new ParkingController(_mockParkingService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task ParkVehicle_WithValidRequest_ReturnsOkObjectResult()
    {
        // arrangement
        var request = new ParkVehicleRequest
        {
            VehicleReg = "TEST123",
            VehicleType = "Small"
        };
        var expectedResponse = new ParkVehicleResponse
        {
            VehicleReg = "TEST123",
            SpaceNumber = 1,
            TimeIn = DateTime.UtcNow
        };
        _mockParkingService
            .Setup(x => x.ParkVehicleAsync(It.IsAny<ParkVehicleRequest>()))
            .ReturnsAsync(expectedResponse);

        // action
        var result = await _controller.ParkVehicle(request);

        // assertions
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ParkVehicleResponse>(okResult.Value);
        Assert.Equal("TEST123", response.VehicleReg);
        Assert.Equal(1, response.SpaceNumber);

        // confirm service was called once
        _mockParkingService.Verify(x => x.ParkVehicleAsync(It.IsAny<ParkVehicleRequest>()), Times.Once);
    }
}