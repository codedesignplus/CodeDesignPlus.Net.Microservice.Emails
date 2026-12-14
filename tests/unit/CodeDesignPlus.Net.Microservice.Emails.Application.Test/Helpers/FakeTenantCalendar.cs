using System.Threading;
using System.Threading.Tasks;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.Test.Helpers;

/// <summary>
/// A tenant calendar with a fixed instant and a fixed zone, to put a test on the boundary of a local day.
/// </summary>
/// <param name="now">The current instant.</param>
/// <param name="zone">The zone of every tenant.</param>
public sealed class FakeTenantCalendar(Instant now, DateTimeZone zone) : ITenantCalendar
{
    public Task<DateTimeZone> GetZoneAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(zone);

    public Task<ZonedDateTime> NowAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(now.InZone(zone));

    public Task<LocalDate> TodayAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(now.InZone(zone).Date);

    public Task<LocalDate> DateOfAsync(Guid tenantId, Instant instant, CancellationToken cancellationToken = default) => Task.FromResult(instant.InZone(zone).Date);

    public Task<CodeDesignPlus.Net.Security.Abstractions.Models.TenantsDue> GetTenantsDueAsync(string jobId, int hour, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task MarkDoneAsync(string jobId, CodeDesignPlus.Net.Security.Abstractions.Models.TenantLocalNow tenant, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
