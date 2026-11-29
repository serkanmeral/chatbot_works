namespace CarbonIT.Helpdesk.Domain.Admin;

public sealed class AdminAction
{
    private AdminAction()
    {
        Name = "";
    }

    public Guid Id { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Name { get; private set; }

    public static AdminAction Record(string name, DateTimeOffset at)
    {
        return new AdminAction
        {
            Id = Guid.NewGuid(),
            Name = name,
            At = at,
        };
    }
}
