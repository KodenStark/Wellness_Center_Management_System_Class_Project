using Microsoft.EntityFrameworkCore;
using Wellness_Center_Management_System_Class_Project.Data;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    /// <summary>Public listing data for one service. Contains no client data (LST-04).</summary>
    public record PublicServiceListing(
        Guid ServiceId,
        string ServiceName,
        string? Description,
        int DurationMinutes,
        long PriceCents,
        Guid BusinessId,
        string BusinessName,
        IReadOnlyList<string> ProviderNames,
        IReadOnlyList<PublicLocation> Locations);

    public record PublicLocation(Guid LocationId, string Name, string Address);

    /// <summary>
    /// Read-only listings for signed-out visitors (Home page, search, Marketplace).
    ///
    /// SECURITY: this is the ONLY class that may call IgnoreQueryFilters(), because public
    /// pages have no business set and the tenant filters would otherwise hide everything.
    /// Every query here must:
    ///   - project into the public records above (never return entities), and
    ///   - select only public listing fields: no clients, bookings, payments, notes or staff accounts.
    /// </summary>
    public class PublicListingService
    {
        private const int MaxResults = 100;

        private readonly AppDbContext _db;

        public PublicListingService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Active services from businesses with an active subscription.
        /// <paramref name="search"/> matches the service name, description or business name;
        /// <paramref name="location"/> matches a location's name or address.
        /// </summary>
        public async Task<List<PublicServiceListing>> SearchAsync(string? search = null, string? location = null, int take = 50)
        {
            var query = PublicServices();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(s =>
                    s.Name.Contains(term) ||
                    (s.Description != null && s.Description.Contains(term)) ||
                    s.Business!.DisplayName.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                var term = location.Trim();
                query = query.Where(s => s.Business!.Locations.Any(l =>
                    l.IsActive && (l.Name.Contains(term) || l.Address.Contains(term))));
            }

            return await query
                .OrderBy(s => s.Name)
                .Take(Math.Clamp(take, 1, MaxResults))
                .Select(ToListing)
                .AsSplitQuery()
                .ToListAsync();
        }

        /// <summary>A single public service, or null if it doesn't exist or isn't publicly listed.</summary>
        public Task<PublicServiceListing?> GetServiceAsync(Guid serviceId) =>
            PublicServices()
                .Where(s => s.ServiceId == serviceId)
                .Select(ToListing)
                .AsSplitQuery()
                .FirstOrDefaultAsync();

        private IQueryable<Models.Service> PublicServices() =>
            _db.Services
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.IsActive && s.Business!.SubscriptionActive);

        private static readonly System.Linq.Expressions.Expression<Func<Models.Service, PublicServiceListing>> ToListing =
            s => new PublicServiceListing(
                s.ServiceId,
                s.Name,
                s.Description,
                s.DurationMinutes,
                s.PriceCents,
                s.BusinessId,
                s.Business!.DisplayName,
                s.EligibleProviders
                    .Where(p => p.InactiveSince == null)
                    .OrderBy(p => p.DisplayName)
                    .Select(p => p.DisplayName)
                    .ToList(),
                s.Business.Locations
                    .Where(l => l.IsActive)
                    .OrderBy(l => l.Name)
                    .Select(l => new PublicLocation(l.LocationID, l.Name, l.Address))
                    .ToList());
    }
}
