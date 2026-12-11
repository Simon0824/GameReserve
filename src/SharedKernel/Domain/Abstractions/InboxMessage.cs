namespace SharedKernel.Domain.Abstractions;
public class InboxMessage
{
  public Guid Id {get; set;}
  public string Type {get; init;} = string.Empty;
  public string Content {get; init;} = string.Empty;
  public DateTime OccuredOnTime {get; set;}
  public DateTime? ProcessedOnTime {get; set;}
  public int RetryCount {get; set;}
  public DateTime? NextRetry {get; set;}
  public string? LockedBy {get; set;}
  public DateTime? LockedUntil {get; set;}
  public string? Error {get; set;}  

  private InboxMessage() {}

  public InboxMessage(Guid messageId, string type, string content, DateTime occuredOnTime)
  {
    Id = messageId;
    Type = type;
    Content = content;
    OccuredOnTime = occuredOnTime;
  }
}