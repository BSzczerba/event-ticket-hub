using EventTicketHub.Infrastructure.Persistence.Interceptors;
using EventTicketHub.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventTicketHub.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EventTicketHubDbContext>
{
    public EventTicketHubDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<EventTicketHubDbContext>()
            .UseNpgsql("Host=localhost;Database=event_ticket_hub_dev;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new EventTicketHubDbContext(options, new AuditableEntityInterceptor(new DateTimeProvider()));
    }
}
