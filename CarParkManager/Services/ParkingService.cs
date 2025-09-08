using System.Runtime.InteropServices.JavaScript;
using Microsoft.EntityFrameworkCore;
using CarParkManager.Data;
using CarParkManager.Models;
using CarParkManager.DTOs;

namespace CarParkManager.Services;

public interface IParkingService
{
    Task<ParkVehicleResponse> ParkVehicleAsync(ParkVehicleRequest request);
    Task<ParkingStatusResponse> GetParkingStatusAsync();
    Task<ExitVehicleResponse> ExitVehicleAsync(ExitVehicleRequest request);
}

public class ParkingService : IParkingService
{
    private readonly ParkingContext _context;

    private readonly Dictionary<VehicleType, decimal> _vehicleRates = new()
    {
        { VehicleType.Small, 0.10m },
        { VehicleType.Medium, 0.20m },
        { VehicleType.Large, 0.40m },
    };

    public ParkingService(ParkingContext context)
    {
        _context = context;
    }

    public async Task<ParkVehicleResponse> ParkVehicleAsync(ParkVehicleRequest request)
    {
        // validate vehicle type
        if (!Enum.TryParse<VehicleType>(request.VehicleType, true, out var vehicleType))
        {
            throw new ArgumentException($"Invalid vehicle type: {request.VehicleType}");
        }
        
        // check if vehicle is already parked
        var alreadyParked = await _context.ParkingSpaces.FirstOrDefaultAsync(
            space => space.VehicleReg == request.VehicleReg && space.IsOccupied
        );
        if (alreadyParked != null)
        {
            throw new InvalidOperationException($"Vehicle, {request.VehicleReg} is already parked");
        }

        // look for first available space
        var availableSpace = await _context.ParkingSpaces
            .FirstOrDefaultAsync(x => !x.IsOccupied);
        if (availableSpace == null)
        {
            throw new InvalidOperationException("No available parking spaces");
        }
        
        var timeIn = DateTime.UtcNow;
        availableSpace.IsOccupied = true;
        availableSpace.VehicleReg = request.VehicleReg;
        availableSpace.VehicleType = vehicleType;
        availableSpace.TimeIn = timeIn;
        await _context.SaveChangesAsync();
        
        return new ParkVehicleResponse
        {
            VehicleReg = request.VehicleReg,
            SpaceNumber = availableSpace.SpaceNumber,
            TimeIn = timeIn
        };
    }

    public async Task<ParkingStatusResponse> GetParkingStatusAsync()
    {
        var occupiedCount = await _context.ParkingSpaces.CountAsync(x => x.IsOccupied);
        var totalSpaces = await _context.ParkingSpaces.CountAsync();
        return new ParkingStatusResponse
        {
            OccupiedSpaces = occupiedCount,
            AvailableSpaces = totalSpaces - occupiedCount
        };
    }

    public async Task<ExitVehicleResponse> ExitVehicleAsync(ExitVehicleRequest request)
    {
        var parkedVehicle =
            await _context.ParkingSpaces.FirstOrDefaultAsync(space =>
                space.VehicleReg == request.VehicleReg && space.IsOccupied
            );
        if (parkedVehicle == null)
        {
            throw new InvalidOperationException($"Vehicle {request.VehicleReg} is not currently parked");
        }

        var timeOut = DateTime.UtcNow;
        var charge = CalculateCost(parkedVehicle.VehicleType!.Value, parkedVehicle.TimeIn!.Value, timeOut);
        // Free up the space
        parkedVehicle.IsOccupied = false;
        parkedVehicle.VehicleReg = null;
        parkedVehicle.VehicleType = null;
        var timeIn = parkedVehicle.TimeIn.Value;
        parkedVehicle.TimeIn = null;

        await _context.SaveChangesAsync();

        return new ExitVehicleResponse
        {
            VehicleReg = request.VehicleReg,
            VehicleCharge = (double)charge,
            TimeIn = timeIn,
            TimeOut = timeOut
        };
    }

    private decimal CalculateCost(VehicleType vehicleType, DateTime tEntry, DateTime tExit)
    {
        var totalMinutes = (decimal)Math.Ceiling((tExit - tEntry).TotalMinutes);
        if (totalMinutes <= 0) return 0;

        // Base charge per minute
        var baseCharge = totalMinutes * _vehicleRates[vehicleType];

        // Additional charge every 5 minutes
        // TODO: Clarify if this is cumulative or just for complete 5-minute intervals
        // Current implementation: £1 for every complete 5-minute period
        var fiveMinuteIntervals = Math.Floor(totalMinutes / 5);
        var additionalCharge = fiveMinuteIntervals * 1.0m;

        return Math.Round(baseCharge + additionalCharge, 2);
    }
}