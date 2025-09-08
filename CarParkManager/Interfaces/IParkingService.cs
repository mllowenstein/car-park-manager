using CarParkManager.DTOs;
using CarParkManager.Data;
using CarParkManager.Models;

namespace CarParkManager.Interfaces;

public interface IParkingService {
    Task<ParkVehicleResponse> ParkVehicleAsync(ParkVehicleRequest request);
    Task<ParkingStatusResponse> GetParkingStatusAsync();
    Task<ExitVehicleResponse> ExitVehicleAsync(ExitVehicleRequest request);
}