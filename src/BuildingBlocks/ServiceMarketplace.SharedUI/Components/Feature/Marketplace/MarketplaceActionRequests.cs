namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed record CategoryActivationRequest(string CategoryId, bool IsActive);

public sealed record OfferingStatusActionRequest(string OfferingId, string Status);
