using Microsoft.AspNetCore.Mvc;
using CarParkManager.Models;
using CarParkManager.DTOs;
using CarParkManager.Services;

namespace CarParkManager.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ParkingController : ControllerBase
    {
        private readonly IParkingService _parkingService;
        private readonly ILogger<ParkingController> _logger;

        public ParkingController(IParkingService parkingService, ILogger<ParkingController> logger)
        {
            _parkingService = parkingService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<ParkVehicleResponse>> ParkVehicle([FromBody] ParkVehicleRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.VehicleReg))
                {
                    return BadRequest("Vehicle registration is required");
                }

                if (string.IsNullOrWhiteSpace(request.VehicleType))
                {
                    return BadRequest("Vehicle type is required");
                }

                var result = await _parkingService.ParkVehicleAsync(request);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request for parking vehicle");
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot park vehicle");
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parking vehicle");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet]
        public async Task<ActionResult<ParkingStatusResponse>> GetParkingStatus()
        {
            try
            {
                var result = await _parkingService.GetParkingStatusAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting parking status");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("exit")]
        public async Task<ActionResult<ExitVehicleResponse>> ExitVehicle([FromBody] ExitVehicleRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.VehicleReg))
                {
                    return BadRequest("Vehicle registration is required");
                }

                var result = await _parkingService.ExitVehicleAsync(request);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot exit vehicle");
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exiting vehicle");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}