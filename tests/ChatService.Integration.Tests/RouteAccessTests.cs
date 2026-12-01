using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Security;
using Platform.Shared.Testing;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Who may call each route, read from the routes themselves: anyone only the process's probes and, where the deployment
/// publishes it, its API document; an admin route only an admin — so a new route cannot open, or an admin route lose its
/// policy, without this test failing.
/// </summary>
[TestFixture]
public sealed class RouteAccessTests : ChatWebAppTestBase
{
    [Test]
    public void TheRoutesAnyoneMayCall_ShouldBeTheProbesAndTheApiDocumentAlone()
    {
        // The test host publishes the API document, as a deployment that sets Diagnostics:ApiDocument does.
        var open = RouteAccess.Of(Factory.Services).Where(route => route.Anonymous).Select(route => route.Route);

        open.Should().BeEquivalentTo("GET /health", "GET /ready", "GET /version", "GET /openapi/{documentName}.json");
    }

    [Test]
    public void EveryAdminRoute_ShouldRequireTheAdminPolicy()
    {
        var admin = RouteAccess.Of(Factory.Services).Where(route => route.Route.Contains(" /admin/", StringComparison.Ordinal)).ToList();

        admin.Should().NotBeEmpty();
        admin.Where(route => route.Anonymous || !route.Policies.Contains(PlatformPolicies.Admin))
            .Select(route => route.Route)
            .ShouldBeNone();
    }
}
