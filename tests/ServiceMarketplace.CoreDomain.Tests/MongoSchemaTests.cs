using ServiceMarketplace.Booking.Infrastructure.Persistence;
using ServiceMarketplace.Commerce.Infrastructure.Persistence;
using ServiceMarketplace.Compliance.Infrastructure.Persistence;
using ServiceMarketplace.Marketplace.Infrastructure.Persistence;
using ServiceMarketplace.Messaging.Infrastructure.Persistence;
using ServiceMarketplace.Notifications.Infrastructure.Persistence;
using ServiceMarketplace.Parties.Infrastructure.Persistence;
using ServiceMarketplace.Reputation.Infrastructure.Persistence;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MongoSchemaTests
{
    [TestMethod]
    public void Parties_Indexes_Cover_User_Lookup_Discovery_Review_And_Payout_Queries()
    {
        var userIndexes = PartiesMongoSchema.BuildUserIndexes().Select(index => index.Options.Name).ToArray();
        var providerIndexes = PartiesMongoSchema.BuildProviderProfileIndexes().Select(index => index.Options.Name).ToArray();
        var documentIndexes = PartiesMongoSchema.BuildUploadedDocumentIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(userIndexes, "ux_parties_users_normalized_email");
        CollectionAssert.Contains(providerIndexes, "ix_parties_provider_profiles_visibility_category");
        CollectionAssert.Contains(providerIndexes, "ix_parties_provider_profiles_visibility_zone");
        CollectionAssert.Contains(providerIndexes, "ix_parties_provider_profiles_review_queue");
        CollectionAssert.Contains(providerIndexes, "ix_parties_provider_profiles_payout_verification");
        CollectionAssert.DoesNotContain(providerIndexes, "ix_parties_provider_profiles_visibility_category_zone");
        CollectionAssert.DoesNotContain(providerIndexes, "ix_parties_provider_profiles_visibility_zone_verification");
        CollectionAssert.Contains(documentIndexes, "ix_parties_uploaded_documents_owner_status_uploaded_utc");
    }

    [TestMethod]
    public void Marketplace_Indexes_Cover_Taxonomy_Offerings_Discovery_And_Quotes()
    {
        var categoryIndexes = MarketplaceMongoSchema.BuildServiceCategoryIndexes().Select(index => index.Options.Name).ToArray();
        var offeringIndexes = MarketplaceMongoSchema.BuildServiceOfferingIndexes().Select(index => index.Options.Name).ToArray();
        var searchIndexes = MarketplaceMongoSchema.BuildServiceOfferingSearchIndexes().Select(index => index.Options.Name).ToArray();
        var quoteRequestIndexes = MarketplaceMongoSchema.BuildQuoteRequestIndexes().Select(index => index.Options.Name).ToArray();
        var quoteIndexes = MarketplaceMongoSchema.BuildQuoteIndexes().Select(index => index.Options.Name).ToArray();
        var quoteAcceptanceIndexes = MarketplaceMongoSchema.BuildQuoteAcceptanceIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(categoryIndexes, "ux_marketplace_service_categories_slug");
        CollectionAssert.Contains(categoryIndexes, "ix_marketplace_service_categories_parent_active_sort");
        CollectionAssert.Contains(offeringIndexes, "ix_marketplace_service_offerings_provider_status_updated_utc");
        CollectionAssert.Contains(offeringIndexes, "ix_marketplace_service_offerings_category_status");
        CollectionAssert.Contains(searchIndexes, "ix_marketplace_offering_search_category_searchable");
        CollectionAssert.Contains(searchIndexes, "ix_marketplace_offering_search_zone_searchable");
        CollectionAssert.Contains(searchIndexes, "ix_marketplace_offering_search_provider_slug_status");
        CollectionAssert.Contains(searchIndexes, "ix_marketplace_offering_search_price");
        CollectionAssert.Contains(searchIndexes, "ix_marketplace_offering_search_verified_instant");
        CollectionAssert.Contains(searchIndexes, "tx_marketplace_offering_search_text");
        CollectionAssert.Contains(quoteRequestIndexes, "ux_marketplace_quote_requests_idempotency_key");
        CollectionAssert.Contains(quoteRequestIndexes, "ix_marketplace_quote_requests_customer_status_submitted_utc");
        CollectionAssert.Contains(quoteRequestIndexes, "ix_marketplace_quote_requests_provider_status_submitted_utc");
        CollectionAssert.Contains(quoteRequestIndexes, "ix_marketplace_quote_requests_category_zone_status_submitted_utc");
        CollectionAssert.Contains(quoteIndexes, "ux_marketplace_quotes_request_provider");
        CollectionAssert.Contains(quoteIndexes, "ux_marketplace_quotes_idempotency_key");
        CollectionAssert.Contains(quoteIndexes, "ix_marketplace_quotes_provider_status_submitted_utc");
        CollectionAssert.Contains(quoteIndexes, "ix_marketplace_quotes_request_status");
        CollectionAssert.Contains(quoteAcceptanceIndexes, "ux_marketplace_quote_acceptances_quote_request_id");
        CollectionAssert.Contains(quoteAcceptanceIndexes, "ux_marketplace_quote_acceptances_request_idempotency_key");
    }

    [TestMethod]
    public void Booking_Indexes_Cover_Lifecycle_And_Action_Queries()
    {
        var bookingIndexes = BookingMongoSchema.BuildBookingIndexes().Select(index => index.Options.Name).ToArray();
        var bookingActionIndexes = BookingMongoSchema.BuildBookingActionIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(bookingIndexes, "ux_booking_bookings_quote_id");
        CollectionAssert.Contains(bookingIndexes, "ux_booking_bookings_idempotency_key");
        CollectionAssert.Contains(bookingIndexes, "ix_booking_bookings_customer_status_window_start");
        CollectionAssert.Contains(bookingIndexes, "ix_booking_bookings_provider_status_window_start");
        CollectionAssert.Contains(bookingIndexes, "ix_booking_bookings_provider_window");
        CollectionAssert.Contains(bookingIndexes, "ix_booking_bookings_offering_status");
        CollectionAssert.Contains(bookingActionIndexes, "ux_booking_actions_booking_action_idempotency");
        CollectionAssert.Contains(bookingActionIndexes, "ix_booking_actions_booking_created_utc");
    }

    [TestMethod]
    public void Reputation_Indexes_Cover_Review_And_Summary_Queries()
    {
        var reviewIndexes = ReputationMongoSchema.BuildReviewIndexes().Select(index => index.Options.Name).ToArray();
        var summaryIndexes = ReputationMongoSchema.BuildSummaryIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(reviewIndexes, "ux_reputation_reviews_booking_id");
        CollectionAssert.Contains(reviewIndexes, "ux_reputation_reviews_idempotency_key");
        CollectionAssert.Contains(reviewIndexes, "ix_reputation_reviews_provider_status_submitted_utc");
        CollectionAssert.Contains(reviewIndexes, "ix_reputation_reviews_customer_submitted_utc");
        Assert.IsEmpty(summaryIndexes);
    }

    [TestMethod]
    public void Messaging_Indexes_Cover_Thread_And_Idempotent_Message_Lookups()
    {
        var threadIndexes = MessagingMongoSchema.BuildConversationThreadIndexes().Select(index => index.Options.Name).ToArray();
        var messageIndexes = MessagingMongoSchema.BuildMessageIndexes().Select(index => index.Options.Name).ToArray();
        var readStateIndexes = MessagingMongoSchema.BuildConversationReadStateIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(threadIndexes, "ix_messaging_conversation_threads_participant_updated_utc");
        CollectionAssert.Contains(threadIndexes, "ux_messaging_conversation_threads_related_entity");
        CollectionAssert.DoesNotContain(threadIndexes, "ix_messaging_conversation_threads_related_entity");
        CollectionAssert.Contains(messageIndexes, "ux_messaging_messages_thread_idempotency_key");
        CollectionAssert.Contains(readStateIndexes, "ux_messaging_read_states_thread_participant");
        CollectionAssert.Contains(readStateIndexes, "ix_messaging_read_states_participant_unread");
    }

    [TestMethod]
    public void Notifications_Indexes_Cover_Recipient_Read_And_Context_Lookups()
    {
        var notificationIndexes = NotificationsMongoSchema.BuildNotificationIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(notificationIndexes, "ix_notifications_recipient_status_created_utc");
        CollectionAssert.Contains(notificationIndexes, "ix_notifications_recipient_read_created_utc");
        CollectionAssert.Contains(notificationIndexes, "ux_notifications_recipient_idempotency_key");
        CollectionAssert.Contains(notificationIndexes, "ix_notifications_context_created_utc");
    }

    [TestMethod]
    public void Commerce_And_Compliance_Indexes_Cover_Finance_And_Audit_Lookups()
    {
        var paymentIndexes = CommerceMongoSchema.BuildPaymentTransactionIndexes().Select(index => index.Options.Name).ToArray();
        var auditIndexes = ComplianceMongoSchema.BuildAuditEntryIndexes().Select(index => index.Options.Name).ToArray();

        CollectionAssert.Contains(paymentIndexes, "ux_commerce_payment_transactions_idempotency_key");
        CollectionAssert.Contains(paymentIndexes, "ix_commerce_payment_transactions_provider_status_created_utc");
        CollectionAssert.Contains(auditIndexes, "ix_compliance_audit_entries_aggregate_occurred_utc");
        CollectionAssert.Contains(auditIndexes, "ix_compliance_audit_entries_correlation_occurred_utc");
    }
}
