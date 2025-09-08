
namespace CarParkManager.DTOs;

// Request/Response DTOs
public class ParkVehicleRequest
{
    public string VehicleReg { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;
}

public class ParkVehicleResponse
{
    public string VehicleReg { get; set; } = string.Empty;
    public int SpaceNumber { get; set; }
    public DateTime TimeIn { get; set; }
}