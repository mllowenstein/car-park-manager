
using CarParkManager.Models;
using CarParkManager.DTOs;
using CarParkManager.Interfaces;

namespace CarParkManager.Services;

/// <summary>
/// Lightweight custom logging service for parking domain events
/// </summary>
public class ParkingLoggerService : IParkingLoggerService {
    private readonly ILogger<ParkingLoggerService> _logger;
    private readonly Dictionary<string, (string operation, DateTime start)> _operations = new();

    public ParkingLoggerService(ILogger<ParkingLoggerService> logger)
    {
        _logger = logger;
    }

    public async Task LogParkingEventAsync(string eventType, string vehicleReg, object? data = null)
    {
        var logData = new
        {
            EventType = eventType,
            VehicleReg = vehicleReg,
            Timestamp = DateTime.UtcNow,
            Data = data
        };

        _logger.LogInformation("Parking Event: {EventType} for {VehicleReg} - {@Data}", 
            eventType, vehicleReg, logData);

        // Simple async business metrics (could write to database/metrics service)
        await RecordBusinessMetricAsync(eventType, vehicleReg, data);
    }

    public async Task LogPerformanceAsync(string operation, TimeSpan duration, bool success = true)
    {
        var level = duration.TotalMilliseconds > 1000 ? LogLevel.Warning : LogLevel.Information;
        
        _logger.Log(level, "Performance: {Operation} took {Duration}ms - Success: {Success}",
            operation, Math.Round(duration.TotalMilliseconds, 2), success);

        await Task.CompletedTask; // Placeholder for metrics collection
    }

    public string StartOperation(string operationName)
    {
        var correlationId = $"op_{Guid.NewGuid():N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        _operations[correlationId] = (operationName, DateTime.UtcNow);
        
        _logger.LogDebug("Started operation {Operation} with correlation {CorrelationId}", 
            operationName, correlationId);
        
        return correlationId;
    }

    public async Task CompleteOperationAsync(string correlationId, bool success = true, object? result = null)
    {
        if (_operations.TryGetValue(correlationId, out var operation))
        {
            var duration = DateTime.UtcNow - operation.start;
            await LogPerformanceAsync(operation.operation, duration, success);
            
            _logger.LogInformation("Completed {Operation} in {Duration}ms - Success: {Success} {@Result}",
                operation.operation, Math.Round(duration.TotalMilliseconds, 2), success, result);
            
            _operations.Remove(correlationId);
        }
    }

    private async Task RecordBusinessMetricAsync(string eventType, string vehicleReg, object? data)
    {
        // Simple business event recording - could be enhanced to write to metrics DB
        try
        {
            var metric = new
            {
                Event = eventType,
                Vehicle = vehicleReg,
                Timestamp = DateTime.UtcNow,
                Data = data
            };

            // TODO: In production, write to metrics store (Redis, InfluxDB, etc.)
            _logger.LogDebug("Business Metric: {@Metric}", metric);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to record business metric for {EventType}", eventType);
        }
    }
}


/// <summary>
/// Extension methods for easy logging integration
/// </summary>
public static class ParkingLoggerExtensions {
    public static async Task LogVehicleParkedAsync(this IParkingLoggerService logger, 
        string vehicleReg, VehicleType vehicleType, int spaceNumber)
    {
        await logger.LogParkingEventAsync("VehicleParked", vehicleReg, new 
        { 
            VehicleType = vehicleType.ToString(), 
            SpaceNumber = spaceNumber 
        });
    }

    public static async Task LogVehicleExitedAsync(this IParkingLoggerService logger,
        string vehicleReg, double charge, TimeSpan parkingDuration)
    {
        await logger.LogParkingEventAsync("VehicleExited", vehicleReg, new 
        { 
            Charge = charge, 
            ParkingDurationMinutes = Math.Round(parkingDuration.TotalMinutes, 1) 
        });
    }

    public static async Task LogParkingStatusAsync(this IParkingLoggerService logger,
        int available, int occupied)
    {
        await logger.LogParkingEventAsync("StatusQuery", "SYSTEM", new 
        { 
            AvailableSpaces = available, 
            OccupiedSpaces = occupied,
            OccupancyRate = Math.Round((double)occupied / (available + occupied) * 100, 1)
        });
    }
}