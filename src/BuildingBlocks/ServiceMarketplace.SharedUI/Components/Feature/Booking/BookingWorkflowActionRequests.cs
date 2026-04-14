namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public sealed record InstantBookingActionRequest;
public sealed record SelectBookingActionRequest(string BookingId);
public sealed record BookingConfirmationActionRequest(string BookingId);
public sealed record BookingCancellationActionRequest(string BookingId);
public sealed record BookingRescheduleActionRequest(string BookingId);
public sealed record BookingReviewActionRequest(string BookingId);
public sealed record ProviderBookingDecisionActionRequest(string BookingId, bool Accept);
public sealed record ProviderBookingExecutionActionRequest(string BookingId, string Action);
