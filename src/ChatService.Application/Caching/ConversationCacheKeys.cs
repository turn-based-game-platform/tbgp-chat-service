using Platform.Shared.Caching;

namespace TurnBasedGame.ChatService.Application.Caching;

/// <summary>
/// Type-safe cache key for a conversation's participants (no magic strings), built on the
/// platform <see cref="CacheKey"/> convention → <c>chat:conversation:{id}</c>. Participants
/// are immutable after creation, so this is a long-TTL, no-invalidation cache used purely
/// for the authorization check on message reads.
/// </summary>
public static class ConversationCacheKeys
{
    /// <summary>Participants never change → cache for a long time; no eviction needed.</summary>
    public static readonly TimeSpan Ttl = TimeSpan.FromHours(1);

    /// <summary>Key for a conversation's participants → <c>chat:conversation:{id}</c>.</summary>
    public static string ById(Guid conversationId) => CacheKey.Of("chat", "conversation", conversationId.ToString());
}
