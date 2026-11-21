using FluentValidation;
using Platform.Shared.Validation;
using TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Validation;

// The two reads of one feed — the players' and the admins' — take the same page request.

public sealed class GetMessagesQueryValidator : AbstractValidator<GetMessagesQuery>
{
    public GetMessagesQueryValidator()
        => Include(new CursorPageRules<GetMessagesQuery>(x => x.Page, ChatLists.MessageSorts));
}

public sealed class GetAdminConversationMessagesQueryValidator : AbstractValidator<GetAdminConversationMessagesQuery>
{
    public GetAdminConversationMessagesQueryValidator()
        => Include(new CursorPageRules<GetAdminConversationMessagesQuery>(x => x.Page, ChatLists.MessageSorts));
}
