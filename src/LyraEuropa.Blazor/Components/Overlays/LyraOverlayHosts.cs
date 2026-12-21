using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace LyraEuropa.Blazor.Components;

internal static class LyraOverlayHosts
{
    private const string LegacyFrenchCloseLabel = "Fermer";

    internal static RenderFragment Dialog(LyraOverlayService service, Func<bool, Task> openChanged) => builder =>
    {
        // One snapshot per render: a dialog opened or closed from another thread meanwhile changes the next one.
        var snapshot = service.DialogSnapshot;
        var dialogs = snapshot.Requests;
        if (dialogs.Count == 0)
        {
            return;
        }

        var sequence = 0;
        for (var index = 0; index < dialogs.Count; index++)
        {
            var dialog = dialogs[index];
            builder.OpenComponent<LyraDialog>(sequence++);
            builder.SetKey(snapshot.Keys[index]);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Open), true);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Title), dialog.Title);
            builder.AddAttribute(
                sequence++,
                nameof(LyraDialog.CloseLabel),
                string.Equals(dialog.CloseLabel, LegacyFrenchCloseLabel, StringComparison.Ordinal)
                    ? null
                    : dialog.CloseLabel);
            builder.AddAttribute(sequence++, nameof(LyraDialog.CloseOnBackdrop), dialog.CloseOnBackdrop);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Dismissible), dialog.Dismissible);
            builder.AddAttribute(sequence++, nameof(LyraDialog.ShowClose), dialog.ShowClose);
            builder.AddAttribute(sequence++, nameof(LyraDialog.InitialFocus), dialog.InitialFocus);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Draggable), dialog.Draggable);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Resizable), dialog.Resizable);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Size), dialog.Size);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Width), dialog.Width);
            builder.AddAttribute(sequence++, nameof(LyraDialog.Intent), dialog.Intent);
            builder.AddAttribute(sequence++, nameof(LyraDialog.OpenChanged), EventCallback.Factory.Create<bool>(service, openChanged));
            builder.AddAttribute(sequence++, nameof(LyraDialog.ChildContent), dialog.Content);
            builder.AddAttribute(sequence++, nameof(LyraDialog.FooterContent), dialog.FooterContent);
            builder.AddAttribute(sequence++, nameof(LyraDialog.TitleContent), dialog.TitleContent);
            builder.AddAttribute(
                sequence++,
                nameof(LyraDialog.AdditionalAttributes),
                index < dialogs.Count - 1
                    ? new Dictionary<string, object?>
                    {
                        ["aria-hidden"] = "true",
                        ["inert"] = string.Empty
                    }
                    : null);
            builder.CloseComponent();
        }
    };

    internal static RenderFragment Notifications(
        LyraOverlayService service,
        Func<string, string> localize,
        LyraNotificationOptions options) => builder =>
    {
        // One snapshot per render: a countdown ending meanwhile changes the next render, not this one.
        var notifications = service.Notifications;
        var position = options.Placement.ToString().ToLowerInvariant();
        // Errors never fold into the pile: what went wrong stays readable in full.
        var errors = options.Group
            ? notifications.Where(notification => notification.Severity == LyraSeverity.Danger).ToList()
            : [];
        var others = options.Group
            ? notifications.Where(notification => notification.Severity != LyraSeverity.Danger).ToList()
            : [.. notifications];
        // A pile only stacks once there are two cards to stack, and only then carries a count.
        var stacked = options.Group && others.Count > 1;
        // A long message widens its card. In a pile every card takes the width of the widest, or
        // the cards stop lining up behind one another.
        var wide = notifications.Any(notification => notification.Message.Length > LyraNotificationStore.LongMessageThreshold);
        builder.OpenElement(0, "section");
        builder.AddAttribute(1, "class", CssClassBuilder.Combine([
            "lyra-notification-region",
            $"lyra-notification-region--{position}",
            options.Group ? "lyra-notification-region--grouped" : null,
            wide ? "lyra-notification-region--wide" : null]));
        builder.AddAttribute(2, "aria-label", localize("NotificationsRegionLabel"));

        if (!options.Group)
        {
            Cards(builder, 10, others, service, options);
        }
        else
        {
            Cards(builder, 20, errors, service, options);

            // The pile element is there as soon as grouping is on, even for a single card: a card
            // that changed parent when the second one arrived would be rebuilt, its tint restarting.
            builder.OpenElement(30, "div");
            builder.AddAttribute(31, "class", stacked
                ? "lyra-notification-region__pile lyra-notification-region__pile--stacked"
                : "lyra-notification-region__pile");
            Cards(builder, 32, others, service, options);

            builder.CloseElement();

            if (stacked)
            {
                builder.OpenElement(40, "p");
                builder.AddAttribute(41, "class", "lyra-notification-region__count");
                builder.AddContent(42, others.Count);
                builder.CloseElement();
            }
        }

        builder.CloseElement();
    };

    // One region around the whole list: the keys only match cards that share a sibling range, so a
    // region per card would rebuild every card after one that closes, restarting its tint.
    private static void Cards(RenderTreeBuilder builder, int sequence, IEnumerable<LyraNotificationMessage> notifications, LyraOverlayService service, LyraNotificationOptions options)
    {
        builder.OpenRegion(sequence);
        foreach (var notification in notifications)
        {
            Card(builder, notification, service, options);
        }

        builder.CloseRegion();
    }

    private static void Card(RenderTreeBuilder builder, LyraNotificationMessage notification, LyraOverlayService service, LyraNotificationOptions options)
    {
        builder.OpenComponent<LyraNotification>(0);
        builder.SetKey(notification.Id);
        builder.AddAttribute(1, nameof(LyraNotification.Message), notification.Message);
        builder.AddAttribute(2, nameof(LyraNotification.Title), notification.Title);
        builder.AddAttribute(3, nameof(LyraNotification.Severity), notification.Severity);
        builder.AddAttribute(4, nameof(LyraNotification.Dismissible), options.Dismissible);
        builder.AddAttribute(5, nameof(LyraNotification.ShowCountdown), options.ShowCountdown);
        builder.AddAttribute(6, nameof(LyraNotification.Duration), notification.Duration);
        builder.AddAttribute(7, nameof(LyraNotification.DetailsHref), notification.DetailsHref);
        builder.AddAttribute(8, nameof(LyraNotification.OnHoldChange), EventCallback.Factory.Create<bool>(service, held =>
        {
            if (held)
            {
                service.PauseNotification(notification.Id);
            }
            else
            {
                service.ResumeNotification(notification.Id);
            }
        }));
        builder.AddAttribute(9, nameof(LyraNotification.OnDismiss), EventCallback.Factory.Create(service, () => { service.Dismiss(notification.Id); }));
        // Notify refuses an action without its text: one comes with the other.
        if (notification.Action is { } action)
        {
            builder.AddAttribute(10, nameof(LyraNotification.ActionText), notification.ActionText);
            builder.AddAttribute(11, nameof(LyraNotification.OnActionClick), EventCallback.Factory.Create(service, async () =>
            {
                // Closed first: the action runs once, even if the reader clicks again while it works.
                if (service.Dismiss(notification.Id))
                {
                    await action();
                }
            }));
        }
        builder.CloseComponent();
    }

    internal static RenderFragment Portal(LyraOverlayCoordinator coordinator) => builder =>
    {
        if (coordinator.Entries.Count == 0)
        {
            return;
        }

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "lyra-overlay-portal");
        builder.AddAttribute(2, "data-overlay-count", coordinator.Entries.Count);
        // Keyed by owner: without a key, a menu opening in the place another just left reused its
        // element, so the new menu's element reference was never captured.
        foreach (var entry in coordinator.Entries)
        {
            builder.OpenElement(3, "div");
            builder.SetKey(entry.Owner);
            builder.AddAttribute(4, "class", $"lyra-overlay-portal__entry lyra-overlay-portal__entry--{entry.Kind.ToString().ToLowerInvariant()}");
            builder.OpenComponent<LyraPortalSlot>(5);
            builder.AddAttribute(6, nameof(LyraPortalSlot.Coordinator), coordinator);
            builder.AddAttribute(7, nameof(LyraPortalSlot.Owner), entry.Owner);
            builder.CloseComponent();
            builder.CloseElement();
        }
        builder.CloseElement();
    };
}
