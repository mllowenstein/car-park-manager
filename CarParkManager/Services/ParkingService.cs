using Microsoft.EntityFrameworkCore;
using CarParkManager.Data;
using CarParkManager.DTOs;
using CarParkManager.Models;

namespace CarParkManager.Services
{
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
            { VehicleType.Large, 0.40m }
        };

        public ParkingService(ParkingContext context)
        {
            _context = context;
        }

        public async Task<ParkVehicleResponse> ParkVehicleAsync(ParkVehicleRequest request)
        {
            // Validate vehicle type
            if (!Enum.TryParse<VehicleType>(request.VehicleType, true, out var vehicleType))
            {
                throw new ArgumentException($"Invalid vehicle type: {request.VehicleType}");
            }

            // Check if vehicle is already parked
            var existingParking = await _context.ParkingSpaces
                .FirstOrDefaultAsync(x => x.VehicleReg == request.VehicleReg && x.IsOccupied);
            
            if (existingParking != null)
            {
                throw new InvalidOperationException($"Vehicle {request.VehicleReg} is already parked in space {existingParking.SpaceNumber}");
            }

            // Find first available space
            var availableSpace = await _context.ParkingSpaces
                .FirstOrDefaultAsync(x => !x.IsOccupied);

            if (availableSpace == null)
            {
                throw new InvalidOperationException("No available parking spaces");
            }

            // Allocate the space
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
            var parkedVehicle = await _context.ParkingSpaces
                .FirstOrDefaultAsync(x => x.VehicleReg == request.VehicleReg && x.IsOccupied);

            if (parkedVehicle == null)
            {
                throw new InvalidOperationException($"Vehicle {request.VehicleReg} is not currently parked");
            }

            var timeOut = DateTime.UtcNow;
            var charge = CalculateCharge(parkedVehicle.VehicleType!.Value, parkedVehicle.TimeIn!.Value, timeOut);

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

        private decimal CalculateCharge(VehicleType vehicleType, DateTime timeIn, DateTime timeOut)
        {
            var totalMinutes = (decimal)Math.Ceiling((timeOut - timeIn).TotalMinutes);
            
            if (totalMinutes <= 0) return 0;

            // Base charge per minute
            var baseCharge = totalMinutes * _vehicleRates[vehicleType];

            // Additional charge every 5 minutes
            var fiveMinuteIntervals = Math.Floor(totalMinutes / 5);
            var additionalCharge = fiveMinuteIntervals * 1.0m;

            return Math.Round(baseCharge + additionalCharge, 2);
        }
    }
}