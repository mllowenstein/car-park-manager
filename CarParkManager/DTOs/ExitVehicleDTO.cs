
namespace CarParkManager.DTOs;

public class ExitVehicleRequest {
  public string VehicleReg { get; set; } = string.Empty;
}

public class ExitVehicleResponse {
  public string VehicleReg { get; set; } = string.Empty;
  public double VehicleCharge { get; set; }
  public DateTime TimeIn { get; set; }
  public DateTime TimeOut { get; set; }
}