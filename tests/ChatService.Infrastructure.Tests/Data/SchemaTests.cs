using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Tests.Data;

[TestFixture]
public sealed class SchemaTests
{
    [Test]
    public void TheServicesTables_ShouldHaveNoShadowProperty_ButTheConcurrencyToken()
    {
        using var context = new ChatDbContextFactory().CreateDbContext([]);

        SchemaChecks.ShadowProperties(context.Model, typeof(Conversation).Assembly).Should().BeEmpty();
    }
}
