using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Tests.Data;

/// <summary>
/// The service's own tables have no shadow property but the concurrency token: a shadow property is a column no code
/// sets, and it usually comes from a relationship named by a string that matches no member. Read from the model the
/// migrations are generated from; no database needed. MassTransit's tables are its own business.
/// </summary>
[TestFixture]
public sealed class SchemaTests
{
    private const string ConcurrencyToken = "xmin";

    [Test]
    public void TheServicesTables_ShouldHaveNoShadowProperty_ButTheConcurrencyToken()
    {
        using var context = new ChatDbContextFactory().CreateDbContext([]);

        var shadows = context.Model.GetEntityTypes()
            .Where(entity => entity.ClrType.Assembly == typeof(Conversation).Assembly)
            .SelectMany(entity => entity.GetProperties()
                .Where(property => property.IsShadowProperty() && property.Name != ConcurrencyToken)
                .Select(property => $"{entity.DisplayName()}.{property.Name}"));

        shadows.Should().BeEmpty();
    }
}
