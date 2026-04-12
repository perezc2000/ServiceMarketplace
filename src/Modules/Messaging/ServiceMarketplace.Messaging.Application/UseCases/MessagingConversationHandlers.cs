using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Messaging.Application.UseCases;

public sealed record EnsureConversationThreadCommand(string CurrentUserId, EnsureConversationThreadRequest Request);
public sealed record GetConversationThreadByContextQuery(string CurrentUserId, string RelatedEntityType, string RelatedEntityId);
public sealed record ListConversationMessagesQuery(string CurrentUserId, string ThreadId, int Take);
public sealed record SendConversationMessageCommand(string CurrentUserId, string ThreadId, SendConversationMessageRequest Request);

public sealed class EnsureConversationThreadHandler(IConversationThreadRepository threadRepository, TimeProvider timeProvider)
{
    public async Task<Result<ConversationThreadResponse>> HandleAsync(EnsureConversationThreadCommand command, CancellationToken cancellationToken)
    {
        var participantIds = command.Request.ParticipantIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!participantIds.Contains(command.CurrentUserId, StringComparer.OrdinalIgnoreCase))
        {
            return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.forbidden", "The current user must participate in the requested conversation."));
        }

        var existing = await threadRepository.GetByRelatedEntityAsync(command.Request.RelatedEntityType.Trim(), command.Request.RelatedEntityId.Trim(), cancellationToken);
        if (existing is not null)
        {
            var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, existing);
            if (accessValidation.IsFailure)
            {
                return Result<ConversationThreadResponse>.Failure(accessValidation.Error!);
            }

            if (!MessagingHandlerSupport.ParticipantsMatch(existing, participantIds))
            {
                return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.conflict", "The existing conversation participants do not match the requested quote context."));
            }

            return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(existing));
        }

        var threadResult = ConversationThread.Create(
            Guid.NewGuid().ToString("N"),
            command.Request.RelatedEntityType,
            command.Request.RelatedEntityId,
            participantIds,
            timeProvider.GetUtcNow().UtcDateTime);

        if (threadResult.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(threadResult.Error!);
        }

        await threadRepository.SaveAsync(threadResult.Value!, cancellationToken);
        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(threadResult.Value!));
    }
}

public sealed class GetConversationThreadByContextHandler(IConversationThreadRepository threadRepository)
{
    public async Task<Result<ConversationThreadResponse>> HandleAsync(GetConversationThreadByContextQuery query, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByRelatedEntityAsync(query.RelatedEntityType.Trim(), query.RelatedEntityId.Trim(), cancellationToken);
        if (thread is null)
        {
            return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(query.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(accessValidation.Error!);
        }

        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(thread));
    }
}

public sealed class ListConversationMessagesHandler(IConversationThreadRepository threadRepository, IMessageRepository messageRepository)
{
    public async Task<Result<IReadOnlyList<ConversationMessageResponse>>> HandleAsync(ListConversationMessagesQuery query, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(query.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<IReadOnlyList<ConversationMessageResponse>>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(query.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<IReadOnlyList<ConversationMessageResponse>>.Failure(accessValidation.Error!);
        }

        var messages = await messageRepository.ListByThreadAsync(thread.Id, Math.Clamp(query.Take, 1, 100), cancellationToken);
        return Result<IReadOnlyList<ConversationMessageResponse>>.Success(messages.OrderBy(message => message.CreatedUtc).Select(MessagingHandlerSupport.MapMessage).ToArray());
    }
}

public sealed class SendConversationMessageHandler(IConversationThreadRepository threadRepository, IMessageRepository messageRepository, TimeProvider timeProvider)
{
    public async Task<Result<ConversationMessageResponse>> HandleAsync(SendConversationMessageCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationMessageResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationMessageResponse>.Failure(accessValidation.Error!);
        }

        var existingMessage = await messageRepository.GetByIdempotencyKeyAsync(thread.Id, command.Request.IdempotencyKey, cancellationToken);
        if (existingMessage is not null)
        {
            return Result<ConversationMessageResponse>.Success(MessagingHandlerSupport.MapMessage(existingMessage));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var messageResult = Message.Create(Guid.NewGuid().ToString("N"), thread.Id, command.CurrentUserId, command.Request.Body, command.Request.IdempotencyKey, utcNow);
        if (messageResult.IsFailure)
        {
            return Result<ConversationMessageResponse>.Failure(messageResult.Error!);
        }

        messageResult.Value!.MarkDelivered(utcNow);
        thread.RecordMessage(command.Request.Body, utcNow);
        await messageRepository.SaveAsync(messageResult.Value!, cancellationToken);
        await threadRepository.SaveAsync(thread, cancellationToken);
        return Result<ConversationMessageResponse>.Success(MessagingHandlerSupport.MapMessage(messageResult.Value!));
    }
}

internal static class MessagingHandlerSupport
{
    internal static Result ValidateParticipantAccess(string currentUserId, ConversationThread thread)
        => thread.ParticipantIds.Contains(currentUserId, StringComparer.OrdinalIgnoreCase)
            ? Result.Success()
            : Result.Failure(new Error("messaging.conversation_thread.forbidden", "The current user is not a participant in the requested conversation."));

    internal static bool ParticipantsMatch(ConversationThread thread, IReadOnlyCollection<string> requestedParticipantIds)
    {
        var normalizedRequested = requestedParticipantIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var normalizedExisting = thread.ParticipantIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return normalizedExisting.SequenceEqual(normalizedRequested, StringComparer.OrdinalIgnoreCase);
    }

    internal static ConversationThreadResponse MapThread(ConversationThread thread)
        => new(thread.Id, thread.RelatedEntityType, thread.RelatedEntityId, thread.ParticipantIds.ToArray(), thread.Status.ToString(), thread.LastMessagePreview, thread.CreatedUtc, thread.UpdatedUtc);

    internal static ConversationMessageResponse MapMessage(Message message)
        => new(message.Id, message.ThreadId, message.SenderUserId, message.Body, message.State.ToString(), message.CreatedUtc, message.DeliveredUtc);
}
