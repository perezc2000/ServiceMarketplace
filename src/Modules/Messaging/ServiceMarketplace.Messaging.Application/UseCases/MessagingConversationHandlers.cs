using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Messaging.Application.UseCases;

public sealed record EnsureConversationThreadCommand(string CurrentUserId, EnsureConversationThreadRequest Request);
public sealed record GetConversationThreadByContextQuery(string CurrentUserId, string RelatedEntityType, string RelatedEntityId);
public sealed record ListConversationsForParticipantQuery(string CurrentUserId);
public sealed record ListConversationMessagesQuery(string CurrentUserId, string ThreadId, int Take);
public sealed record SendConversationMessageCommand(string CurrentUserId, string ThreadId, SendConversationMessageRequest Request);
public sealed record AddSystemConversationMessageCommand(string CurrentUserId, string ThreadId, AddSystemMessageRequest Request);
public sealed record MarkConversationReadCommand(string CurrentUserId, string ThreadId);
public sealed record GetUnreadMessageCountQuery(string CurrentUserId);
public sealed record CloseConversationCommand(string CurrentUserId, string ThreadId);
public sealed record ArchiveConversationCommand(string CurrentUserId, string ThreadId);

public sealed class EnsureConversationThreadHandler(
    IConversationThreadRepository threadRepository,
    IConversationReadStateRepository readStateRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<ConversationThreadResponse>> HandleAsync(EnsureConversationThreadCommand command, CancellationToken cancellationToken)
    {
        var participants = MessagingHandlerSupport.BuildParticipants(command.Request);
        if (!participants.Any(participant => string.Equals(participant.UserId, command.CurrentUserId, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.forbidden", "The current user must participate in the requested conversation."));
        }

        var existing = await threadRepository.GetByRelatedEntityAsync(command.Request.RelatedEntityType.Trim(), command.Request.RelatedEntityId.Trim(), cancellationToken);
        if (existing is not null)
        {
            var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, existing);
            if (accessValidation.IsFailure)
            {
                return Result<ConversationThreadResponse>.Failure(accessValidation.Error);
            }

            if (!MessagingHandlerSupport.ParticipantsMatch(existing, participants.Select(participant => participant.UserId).ToArray()))
            {
                return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.conflict", "The existing conversation participants do not match the requested communication context."));
            }

            var readState = await readStateRepository.GetAsync(existing.Id, command.CurrentUserId, cancellationToken);
            return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(existing, readState?.UnreadCount ?? 0));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var threadResult = ConversationThread.Create(
            Guid.NewGuid().ToString("N"),
            command.Request.RelatedEntityType,
            command.Request.RelatedEntityId,
            participants,
            utcNow,
            command.Request.Subject,
            command.Request.ContextSummary);

        if (threadResult.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(threadResult.Error);
        }

        var thread = threadResult.Value!;
        await threadRepository.SaveAsync(thread, cancellationToken);
        foreach (var participant in thread.Participants)
        {
            var readState = ConversationReadState.Create(thread.Id, participant.UserId, utcNow).Value!;
            await readStateRepository.SaveAsync(readState, cancellationToken);
        }

        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(thread));
    }
}

public sealed class GetConversationThreadByContextHandler(
    IConversationThreadRepository threadRepository,
    IConversationReadStateRepository readStateRepository)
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
            return Result<ConversationThreadResponse>.Failure(accessValidation.Error);
        }

        var readState = await readStateRepository.GetAsync(thread.Id, query.CurrentUserId, cancellationToken);
        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(thread, readState?.UnreadCount ?? 0));
    }
}

public sealed class ListConversationsForParticipantHandler(
    IConversationThreadRepository threadRepository,
    IConversationReadStateRepository readStateRepository)
{
    public async Task<Result<IReadOnlyList<ConversationSummaryResponse>>> HandleAsync(ListConversationsForParticipantQuery query, CancellationToken cancellationToken)
    {
        var threads = await threadRepository.ListForParticipantAsync(query.CurrentUserId, cancellationToken);
        var readStates = await readStateRepository.ListForParticipantAsync(query.CurrentUserId, threads.Select(thread => thread.Id), cancellationToken);
        var summaries = threads
            .Select(thread => MessagingHandlerSupport.MapSummary(thread, readStates.GetValueOrDefault(thread.Id)?.UnreadCount ?? 0))
            .ToArray();

        return Result<IReadOnlyList<ConversationSummaryResponse>>.Success(summaries);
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
            return Result<IReadOnlyList<ConversationMessageResponse>>.Failure(accessValidation.Error);
        }

        var messages = await messageRepository.ListByThreadAsync(thread.Id, Math.Clamp(query.Take, 1, 100), cancellationToken);
        return Result<IReadOnlyList<ConversationMessageResponse>>.Success(messages.OrderBy(message => message.CreatedUtc).Select(MessagingHandlerSupport.MapMessage).ToArray());
    }
}

public sealed class SendConversationMessageHandler(
    IConversationThreadRepository threadRepository,
    IMessageRepository messageRepository,
    IConversationReadStateRepository readStateRepository,
    IMessageRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider)
{
    public async Task<Result<ConversationMessageResponse>> HandleAsync(SendConversationMessageCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationMessageResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = thread.EnsureCanAcceptUserMessage(command.CurrentUserId);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationMessageResponse>.Failure(accessValidation.Error);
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
            return Result<ConversationMessageResponse>.Failure(messageResult.Error);
        }

        var message = messageResult.Value!;
        message.MarkDelivered(utcNow);
        thread.RecordMessage(message);
        await messageRepository.SaveAsync(message, cancellationToken);
        await threadRepository.SaveAsync(thread, cancellationToken);
        await UpdateReadStatesAsync(thread, message, utcNow, readStateRepository, cancellationToken);

        var response = MessagingHandlerSupport.MapMessage(message);
        await realtimeNotifier.MessageSentAsync(new ConversationMessageRealtimeEvent(thread.Id, thread.ParticipantIds.ToArray(), response), cancellationToken);
        return Result<ConversationMessageResponse>.Success(response);
    }

    internal static async Task UpdateReadStatesAsync(
        ConversationThread thread,
        Message message,
        DateTime utcNow,
        IConversationReadStateRepository readStateRepository,
        CancellationToken cancellationToken)
    {
        foreach (var participantId in thread.ParticipantIds)
        {
            var readState = await readStateRepository.GetAsync(thread.Id, participantId, cancellationToken)
                ?? ConversationReadState.Create(thread.Id, participantId, utcNow).Value!;

            if (string.Equals(participantId, message.SenderUserId, StringComparison.OrdinalIgnoreCase))
            {
                readState.MarkReadThrough(message.CreatedUtc, utcNow);
            }
            else
            {
                readState.RecordDeliveredMessage(message, utcNow);
            }

            await readStateRepository.SaveAsync(readState, cancellationToken);
        }
    }
}

public sealed class AddSystemConversationMessageHandler(
    IConversationThreadRepository threadRepository,
    IMessageRepository messageRepository,
    IConversationReadStateRepository readStateRepository,
    IMessageRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider)
{
    public async Task<Result<ConversationMessageResponse>> HandleAsync(AddSystemConversationMessageCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationMessageResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationMessageResponse>.Failure(accessValidation.Error);
        }

        var existingMessage = await messageRepository.GetByIdempotencyKeyAsync(thread.Id, command.Request.IdempotencyKey, cancellationToken);
        if (existingMessage is not null)
        {
            return Result<ConversationMessageResponse>.Success(MessagingHandlerSupport.MapMessage(existingMessage));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var messageResult = Message.CreateSystem(Guid.NewGuid().ToString("N"), thread.Id, command.Request.Body, command.Request.SystemCode, command.Request.IdempotencyKey, utcNow);
        if (messageResult.IsFailure)
        {
            return Result<ConversationMessageResponse>.Failure(messageResult.Error);
        }

        var message = messageResult.Value!;
        message.MarkDelivered(utcNow);
        thread.RecordMessage(message);
        await messageRepository.SaveAsync(message, cancellationToken);
        await threadRepository.SaveAsync(thread, cancellationToken);
        await SendConversationMessageHandler.UpdateReadStatesAsync(thread, message, utcNow, readStateRepository, cancellationToken);

        var response = MessagingHandlerSupport.MapMessage(message);
        await realtimeNotifier.MessageSentAsync(new ConversationMessageRealtimeEvent(thread.Id, thread.ParticipantIds.ToArray(), response), cancellationToken);
        return Result<ConversationMessageResponse>.Success(response);
    }
}

public sealed class MarkConversationReadHandler(
    IConversationThreadRepository threadRepository,
    IMessageRepository messageRepository,
    IConversationReadStateRepository readStateRepository,
    IMessageRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider)
{
    public async Task<Result<ConversationUnreadCountResponse>> HandleAsync(MarkConversationReadCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationUnreadCountResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationUnreadCountResponse>.Failure(accessValidation.Error);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var latestMessage = await messageRepository.GetLatestByThreadAsync(thread.Id, cancellationToken);
        var readState = await readStateRepository.GetAsync(thread.Id, command.CurrentUserId, cancellationToken)
            ?? ConversationReadState.Create(thread.Id, command.CurrentUserId, utcNow).Value!;

        readState.MarkReadThrough(latestMessage?.CreatedUtc ?? utcNow, utcNow);
        await readStateRepository.SaveAsync(readState, cancellationToken);
        await realtimeNotifier.ConversationReadAsync(new ConversationReadRealtimeEvent(thread.Id, command.CurrentUserId, readState.UnreadCount), cancellationToken);

        return Result<ConversationUnreadCountResponse>.Success(new ConversationUnreadCountResponse(command.CurrentUserId, readState.UnreadCount));
    }
}

public sealed class GetUnreadMessageCountHandler(IConversationReadStateRepository readStateRepository)
{
    public async Task<Result<ConversationUnreadCountResponse>> HandleAsync(GetUnreadMessageCountQuery query, CancellationToken cancellationToken)
    {
        var unreadCount = await readStateRepository.CountUnreadAsync(query.CurrentUserId, cancellationToken);
        return Result<ConversationUnreadCountResponse>.Success(new ConversationUnreadCountResponse(query.CurrentUserId, unreadCount));
    }
}

public sealed class CloseConversationHandler(IConversationThreadRepository threadRepository, TimeProvider timeProvider)
{
    public async Task<Result<ConversationThreadResponse>> HandleAsync(CloseConversationCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(accessValidation.Error);
        }

        var closeResult = thread.Close(timeProvider.GetUtcNow().UtcDateTime);
        if (closeResult.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(closeResult.Error);
        }

        await threadRepository.SaveAsync(thread, cancellationToken);
        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(thread));
    }
}

public sealed class ArchiveConversationHandler(IConversationThreadRepository threadRepository, TimeProvider timeProvider)
{
    public async Task<Result<ConversationThreadResponse>> HandleAsync(ArchiveConversationCommand command, CancellationToken cancellationToken)
    {
        var thread = await threadRepository.GetByIdAsync(command.ThreadId, cancellationToken);
        if (thread is null)
        {
            return Result<ConversationThreadResponse>.Failure(new Error("messaging.conversation_thread.missing", "The requested conversation thread could not be found."));
        }

        var accessValidation = MessagingHandlerSupport.ValidateParticipantAccess(command.CurrentUserId, thread);
        if (accessValidation.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(accessValidation.Error);
        }

        var archiveResult = thread.Archive(timeProvider.GetUtcNow().UtcDateTime);
        if (archiveResult.IsFailure)
        {
            return Result<ConversationThreadResponse>.Failure(archiveResult.Error);
        }

        await threadRepository.SaveAsync(thread, cancellationToken);
        return Result<ConversationThreadResponse>.Success(MessagingHandlerSupport.MapThread(thread));
    }
}

internal static class MessagingHandlerSupport
{
    internal static Result ValidateParticipantAccess(string currentUserId, ConversationThread thread)
        => thread.HasParticipant(currentUserId)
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

    internal static ConversationParticipant[] BuildParticipants(EnsureConversationThreadRequest request)
    {
        if (request.Participants is { Length: > 0 })
        {
            return request.Participants
                .Where(participant => !string.IsNullOrWhiteSpace(participant.UserId))
                .Select(participant => new ConversationParticipant(
                    participant.UserId,
                    string.IsNullOrWhiteSpace(participant.DisplayName) ? participant.UserId : participant.DisplayName,
                    Enum.TryParse<ParticipantRole>(participant.Role, true, out var role) ? role : ParticipantRole.Member))
                .ToArray();
        }

        return request.ParticipantIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => new ConversationParticipant(value.Trim(), value.Trim(), ParticipantRole.Member))
            .ToArray();
    }

    internal static ConversationThreadResponse MapThread(ConversationThread thread, int unreadCount = 0)
        => new(
            thread.Id,
            thread.RelatedEntityType,
            thread.RelatedEntityId,
            thread.ParticipantIds.ToArray(),
            thread.Status.ToString(),
            thread.LastMessagePreview,
            thread.CreatedUtc,
            thread.UpdatedUtc,
            thread.Participants.Select(MapParticipant).ToArray(),
            thread.Subject,
            thread.ContextSummary,
            unreadCount);

    internal static ConversationSummaryResponse MapSummary(ConversationThread thread, int unreadCount)
        => new(
            thread.Id,
            thread.RelatedEntityType,
            thread.RelatedEntityId,
            thread.Status.ToString(),
            thread.Subject,
            thread.ContextSummary,
            thread.LastMessagePreview,
            thread.UpdatedUtc,
            thread.Participants.Select(MapParticipant).ToArray(),
            unreadCount);

    internal static ConversationMessageResponse MapMessage(Message message)
        => new(message.Id, message.ThreadId, message.SenderUserId, message.Body, message.State.ToString(), message.CreatedUtc, message.DeliveredUtc, message.Kind.ToString(), message.SystemCode);

    private static ConversationParticipantResponse MapParticipant(ConversationParticipant participant)
        => new(participant.UserId, participant.DisplayName, participant.Role.ToString());
}
