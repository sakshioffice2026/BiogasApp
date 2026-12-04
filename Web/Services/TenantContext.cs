using System.Security.Claims;
using BiogasApp.Utilities;

namespace Web.Services;

public sealed class TenantContext : ITenantContext
{
    public const string ViewCookieName = "tenant_view";
    public const string OwnTenantValue = "own";

    private const string TenantIdClaim = "TenantId";

    private readonly IHttpContextAccessor _http;
    private Guid? _override;

    public TenantContext(IHttpContextAccessor http)
    {
        _http = http;
    }

    private ClaimsPrincipal? User => _http.HttpContext?.User;

    public Guid? TenantId
    {
        get
        {
            if (_override.HasValue)
            {
                return _override;
            }

            var user = User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return Guid.TryParse(user.FindFirstValue(TenantIdClaim), out var id) && id != Guid.Empty
                ? id
                : null;
        }
    }

    public bool IsSuperAdmin =>
        User?.Identity?.IsAuthenticated == true
        && User.IsInRole(RolePermissionMap.SuperAdmin);

    public bool ViewAllTenants =>
     !_override.HasValue
     && IsSuperAdmin
     && !string.Equals(
         _http.HttpContext?.Request.Cookies[ViewCookieName],
         OwnTenantValue,
         StringComparison.Ordinal);
    public IDisposable UseTenant(Guid tenantId)
    {
        var previous = _override;
        _override = tenantId;
        return new Scope(() => _override = previous);
    }

    private sealed class Scope : IDisposable
    {
        private readonly Action _onDispose;
        private bool _disposed;

        public Scope(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _onDispose();
        }
    }
}
