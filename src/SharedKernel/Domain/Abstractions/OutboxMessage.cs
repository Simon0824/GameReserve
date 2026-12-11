using System.Text.Json;

namespace SharedKernel.Domain.Abstractions;
public class OutboxMessage
{
    public Guid Id {get; init;}
    public required string Type {get; init;}
    public required string Content {get; init;}
    public DateTime OccuredOnTime {get; init;}
    public DateTime? ProcessedOnTime {get; set;}
    public int RetryCount {get; set;}
    public DateTime? NextRetry {get; set;}
    public Guid? LockedBy {get; set;}
    public DateTime? LockedUntil {get; set;}
    public string? Error {get; set;}
}