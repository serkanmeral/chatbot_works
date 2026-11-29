using CarbonIT.Helpdesk.Application;

namespace CarbonIT.Helpdesk.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
