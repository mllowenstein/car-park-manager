namespace CarParkManager.Interfaces;

/// <summary>
/// Lightweight custom logging service for parking domain events
/// </summary>
public interface IParkingLoggerService
{
    Task LogParkingEventAsync(string eventType, string vehicleReg, object? data = null);
    Task LogPerformanceAsync(string operation, TimeSpan duration, bool success = true);
    string StartOperation(string operationName);
    Task CompleteOperationAsync(string correlationId, bool success = true, object? result = null);
}