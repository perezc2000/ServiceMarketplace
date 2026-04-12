namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed record QuoteConversationRequest(string RelatedEntityType, string RelatedEntityId, string[] ParticipantIds);
public sealed record QuoteAcceptanceActionRequest(string QuoteRequestId, string QuoteId);
public sealed record ProviderQuoteSubmissionActionRequest(string QuoteRequestId);
