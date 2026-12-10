using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TerraformRegistry.API;
using TerraformRegistry.API.Interfaces;
using TerraformRegistry.Services;
using Xunit.Abstractions;

namespace TerraformRegistry.Tests.IntegrationTests;

/// <summary>
/// The portal calls permission-gated /api routes with the browser's tf-session cookie,
/// not an API key. Those requests must carry the user's role permissions as claims, or
/// the handler's HasPermission check rejects every portal user. API-key helpers
/// (CreateClientWithPermissionsAsync) cannot catch a regression here.
/// </summary>
public class PortalSessionPermissionTests(ITestOutputHelper output) : IntegrationTestBase(output, AuthToken)
{
    protected const string AuthToken = "default-auth-token";

    public static TheoryData<string, string> GatedPortalRoutes => new()
    {
        { "/api/vcs/sources", Permissions.VcsManage },
        { "/api/analytics/downloads/summary", Permissions.AnalyticsView },
        { "/api/admin/roles", Permissions.AdminRoles },
    };

    [Theory]
    [MemberData(nameof(GatedPortalRoutes))]
    public async Task PortalSessionWithGrantedPermissionIsAllowed(string route, string permission)
    {
        var client = await CreatePortalSessionClientAsync([permission]);

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(GatedPortalRoutes))]
    public async Task PortalSessionWithoutPermissionIsForbidden(string route, string permission)
    {
        var otherPermission = permission == Permissions.ModulesRead ? Permissions.ProvidersRead : Permissions.ModulesRead;
        var client = await CreatePortalSessionClientAsync([otherPermission]);

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<HttpClient> CreatePortalSessionClientAsync(string[] permissions)
    {
        using var scope = Factory.Services.CreateScope();
        var apiKeyService = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
        var roleService = scope.ServiceProvider.GetRequiredService<IRoleService>();
        var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();
        var jwtService = scope.ServiceProvider.GetRequiredService<JwtService>();

        var suffix = Guid.NewGuid().ToString("N");
        var user = await apiKeyService.GetOrCreateUserAsync($"portal-{suffix}@example.com", "test", $"portal-{suffix}");
        var role = await roleService.CreateRoleAsync($"portal-role-{suffix}", null, permissions);
        await permissionService.AssignRoleAsync(user.Id, role.Id, null);

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", $"tf-session={jwtService.GenerateToken(user.Id, user.Email, "Portal User", user.Provider)}");
        return client;
    }
}
