using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedUI.Components.Dialogs;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderReview;
using ServiceMarketplace.SharedUI.Components.Feature.Search;

namespace ServiceMarketplace.SharedUI.Tests;

[TestClass]
public sealed class SharedUiInteractionTests
{
    [TestMethod]
    public async Task ConfirmActionDialog_Invokes_ConfirmAndCancelCallbacks()
    {
        var confirmCount = 0;
        var cancelCount = 0;

        var component = new ConfirmActionDialog
        {
            OnConfirm = EventCallback.Factory.Create(this, () => confirmCount++),
            OnCancel = EventCallback.Factory.Create(this, () => cancelCount++)
        };

        await component.TriggerConfirmAsync();
        await component.TriggerCancelAsync();

        Assert.AreEqual(1, confirmCount);
        Assert.AreEqual(1, cancelCount);
    }

    [TestMethod]
    public async Task SearchFilterPanel_Invokes_ApplyAndResetCallbacks()
    {
        var applyCount = 0;
        var resetCount = 0;

        var component = new SearchFilterPanel
        {
            OnApply = EventCallback.Factory.Create(this, () => applyCount++),
            OnReset = EventCallback.Factory.Create(this, () => resetCount++)
        };

        await component.TriggerApplyAsync();
        await component.TriggerResetAsync();

        Assert.AreEqual(1, applyCount);
        Assert.AreEqual(1, resetCount);
    }

    [TestMethod]
    public async Task ProviderOnboardingEditor_Invokes_SaveSubmitAndUploadCallbacks()
    {
        var saveCount = 0;
        var submitCount = 0;
        var uploadCount = 0;

        var component = new ProviderOnboardingEditor
        {
            State = new ProviderOnboardingFormModel(),
            OnSave = EventCallback.Factory.Create(this, () => saveCount++),
            OnSubmit = EventCallback.Factory.Create(this, () => submitCount++),
            OnUploadDocument = EventCallback.Factory.Create(this, () => uploadCount++)
        };

        await component.TriggerSaveAsync();
        await component.TriggerSubmitAsync();
        await component.TriggerUploadDocumentAsync();

        Assert.AreEqual(1, saveCount);
        Assert.AreEqual(1, submitCount);
        Assert.AreEqual(1, uploadCount);
    }

    [TestMethod]
    public async Task ProviderReviewWorkspace_Invokes_ActionAndSelectionCallbacks()
    {
        var selectedProviderId = string.Empty;
        var action = string.Empty;
        var notes = string.Empty;
        var riskNote = string.Empty;

        var component = new ProviderReviewWorkspace
        {
            OnSelectProvider = EventCallback.Factory.Create<string>(this, value => selectedProviderId = value),
            OnApplyAction = EventCallback.Factory.Create<string>(this, value => action = value),
            ReviewNotesChanged = EventCallback.Factory.Create<string>(this, value => notes = value),
            InternalRiskNoteChanged = EventCallback.Factory.Create<string>(this, value => riskNote = value)
        };

        await component.TriggerSelectProviderAsync("provider-42");
        await component.TriggerActionAsync("approve");
        await component.TriggerReviewNotesChangedAsync("All documents validated.");
        await component.TriggerInternalRiskNoteChangedAsync("Low operational risk.");

        Assert.AreEqual("provider-42", selectedProviderId);
        Assert.AreEqual("approve", action);
        Assert.AreEqual("All documents validated.", notes);
        Assert.AreEqual("Low operational risk.", riskNote);
    }

    [TestMethod]
    public async Task ProviderReviewWorkspace_CanTriggerDifferentModerationActions()
    {
        var actions = new List<string>();

        var component = new ProviderReviewWorkspace
        {
            OnApplyAction = EventCallback.Factory.Create<string>(this, value => actions.Add(value))
        };

        await component.TriggerActionAsync("start_review");
        await component.TriggerActionAsync("reject");
        await component.TriggerActionAsync("suspend");
        await component.TriggerActionAsync("add_note");

        CollectionAssert.AreEqual(new[] { "start_review", "reject", "suspend", "add_note" }, actions);
    }
}
