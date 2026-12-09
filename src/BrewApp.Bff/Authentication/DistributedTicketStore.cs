using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Distributed;

namespace BrewApp.Bff.Authentication;

public sealed class DistributedTicketStore(IDistributedCache cache) : ITicketStore
{
    private static readonly DistributedCacheEntryOptions TicketOptions = new()
    {
        SlidingExpiration = TimeSpan.FromHours(8)
    };

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Guid.NewGuid().ToString("N");
        await RenewAsync(key, ticket);
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        await cache.SetAsync(key, TicketSerializer.Default.Serialize(ticket), TicketOptions);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var bytes = await cache.GetAsync(key);
        return bytes is null ? null : TicketSerializer.Default.Deserialize(bytes);
    }

    public Task RemoveAsync(string key) => cache.RemoveAsync(key);
}
