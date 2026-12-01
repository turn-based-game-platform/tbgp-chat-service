using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Web;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// The service's build carries the commit it was built from, which <c>GET /version</c> reports: the SDK reads it from the
/// checkout, and an image's build, which has no checkout, passes it. A test host's own <c>/version</c> names the test
/// runner, so the service's assembly is read here.
/// </summary>
[TestFixture]
public sealed class BuildStampTests
{
    [Test]
    public void TheServicesAssembly_ShouldCarryTheCommitItWasBuiltFrom()
    {
        var version = PlatformVersionInfo.FromAssembly(typeof(Program).Assembly, serviceName: null, environment: "Test");

        version.Commit.Should().MatchRegex("^[0-9a-f]{40}$");
    }
}
