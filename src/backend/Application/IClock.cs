namespace CarbonIT.Helpdesk.Application;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
