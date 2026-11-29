using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Pgvector.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class HelpdeskDbContextFactory : IDesignTimeDbContextFactory<HelpdeskDbContext>
{
    public HelpdeskDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HelpdeskDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=helpdesk;Username=helpdesk;Password=helpdesk",
                options => options.UseVector())
            .Options;

        return new HelpdeskDbContext(options);
    }
}
