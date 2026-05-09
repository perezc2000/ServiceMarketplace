using ServiceMarketplace.Messaging.Domain;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MessagingCommunicationDomainTests
{
    [TestMethod]
    public void ConversationThread_Create_RequiresAtLeastTwoParticipants()
    {
        var result = ConversationThread.Create(
            "thread-1",
            "BookingId",
            "booking-1",
            ["customer.demo@servicemarketplace.local"],
            Utc(2026, 5, 1, 12));

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("messaging.conversation_thread.participants_required", result.Error.Code);
    }

    [TestMethod]
    public void UserMessage_CannotBeSentToClosedConversation()
    {
        var thread = ConversationThread.Create(
            "thread-1",
            "BookingId",
            "booking-1",
            ["customer.demo@servicemarketplace.local", "professional.demo@servicemarketplace.local"],
            Utc(2026, 5, 1, 12)).Value!;
        thread.Close(Utc(2026, 5, 1, 13));

        var result = thread.EnsureCanAcceptUserMessage("customer.demo@servicemarketplace.local");

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("messaging.conversation_thread.inactive", result.Error.Code);
    }

    [TestMethod]
    public void ReadState_IncrementsForRecipients_AndClearsWhenRead()
    {
        var readState = ConversationReadState.Create("thread-1", "professional.demo@servicemarketplace.local", Utc(2026, 5, 1, 12)).Value!;
        var message = Message.Create("message-1", "thread-1", "customer.demo@servicemarketplace.local", "Can you confirm the arrival window?", "key-1", Utc(2026, 5, 1, 12, 10)).Value!;

        readState.RecordDeliveredMessage(message, Utc(2026, 5, 1, 12, 11));
        Assert.AreEqual(1, readState.UnreadCount);

        readState.MarkReadThrough(message.CreatedUtc, Utc(2026, 5, 1, 12, 15));
        Assert.AreEqual(0, readState.UnreadCount);
        Assert.AreEqual(message.CreatedUtc, readState.LastReadMessageCreatedUtc);
    }

    private static DateTime Utc(int year, int month, int day, int hour, int minute = 0)
        => DateTime.SpecifyKind(new DateTime(year, month, day, hour, minute, 0), DateTimeKind.Utc);
}
