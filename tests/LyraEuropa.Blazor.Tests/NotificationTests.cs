using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class NotificationTests : LyraBunitContext
{
    /// <summary>
    /// Renders a host around "Application" on a new overlay service, with the notification options grouped as
    /// <paramref name="group"/> says, or without options when it is null.
    /// </summary>
    private (LyraOverlayService Service, IRenderedComponent<LyraComponentsHost> Host) RenderApplication(bool? group)
    {
        var service = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters =>
        {
            parameters.Add(component => component.OverlayService, service);
            if (group is { } grouped)
            {
                parameters.Add(component => component.Notifications, new LyraNotificationOptions(Group: grouped));
            }

            parameters.AddChildContent("Application");
        });
        return (service, host);
    }

    [Fact]
    public void Action_RunsOnceAndClosesTheNotification()
    {
        var (service, host) = RenderApplication(group: null);
        var runs = 0;

        service.Notify("Déplacé", LyraSeverity.Success, "Succès", null, "Annuler", () =>
        {
            runs++;
            return Task.CompletedTask;
        });

        host.WaitForAssertion(() => Assert.Equal("Annuler", host.Find(".lyra-notification__action").TextContent));
        host.Find(".lyra-notification__action").Click();

        Assert.Equal(1, runs);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".lyra-notification")));
        Assert.Empty(service.Notifications);
    }

    [Fact]
    public void WithoutAction_NoActionButton()
    {
        var (service, host) = RenderApplication(group: null);

        service.Notify("Rien à annuler", LyraSeverity.Info);

        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-notification")));
        Assert.Empty(host.FindAll(".lyra-notification__action"));
    }

    [Fact]
    public void Group_KeepsErrorsOutOfThePileAndCountsOnlyThePile()
    {
        var (service, host) = RenderApplication(group: true);

        service.Notify("Un", LyraSeverity.Info);
        service.Notify("Échec", LyraSeverity.Danger);
        service.Notify("Deux", LyraSeverity.Success);

        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-notification-region__pile--stacked")));
        var region = host.Find(".lyra-notification-region");
        Assert.Equal(2, region.QuerySelectorAll(".lyra-notification-region__pile > .lyra-notification").Length);
        Assert.Single(region.QuerySelectorAll(":scope > .lyra-notification.lyra-notification--danger"));
        Assert.Equal("2", region.QuerySelector(":scope > .lyra-notification-region__count")!.TextContent);
    }

    [Fact]
    public void Group_OneCard_SitsInAnUnstackedPileWithoutACount()
    {
        var (service, host) = RenderApplication(group: true);

        service.Notify("Seule", LyraSeverity.Info);

        // The pile element exists from the first card, so the second one does not move it to a new
        // parent, which would rebuild it and restart its tint.
        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-notification-region__pile > .lyra-notification")));
        Assert.Empty(host.FindAll(".lyra-notification-region__pile--stacked"));
        Assert.Empty(host.FindAll(".lyra-notification-region__count"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dismiss_OldestCard_KeepsTheOthersAlive(bool group)
    {
        var (service, host) = RenderApplication(group);

        service.Notify("Un", LyraSeverity.Info);
        service.Notify("Deux", LyraSeverity.Info);
        service.Notify("Trois", LyraSeverity.Info);
        host.WaitForAssertion(() => Assert.Equal(3, host.FindComponents<LyraNotification>().Count));
        var survivors = host.FindComponents<LyraNotification>().Skip(1).Select(card => card.Instance).ToList();

        service.Dismiss(service.Notifications[0].Id);

        // A card rebuilt when an older one goes would restart its tint and forget that it is held.
        host.WaitForAssertion(() => Assert.Equal(2, host.FindComponents<LyraNotification>().Count));
        Assert.Equal(survivors, host.FindComponents<LyraNotification>().Select(card => card.Instance));
    }

    [Theory]
    [InlineData(300, 5, 5)]
    [InlineData(301, 5, 8)]
    [InlineData(350, 5, 8)]
    [InlineData(1000, 5, 14)]
    [InlineData(1000, 20, 20)]
    [InlineData(4000, 5, 30)]
    public void Store_LongMessage_LivesLongEnoughToBeRead(int length, double requestedSeconds, double expectedSeconds)
    {
        var life = LyraNotificationStore.LifeFor(new string('a', length), TimeSpan.FromSeconds(requestedSeconds));

        Assert.Equal(expectedSeconds, life.TotalSeconds, 3);
    }

    [Fact]
    public void Store_MessageThatStaysUntilDismissed_Stays()
    {
        Assert.Equal(TimeSpan.Zero, LyraNotificationStore.LifeFor(new string('a', 4000), TimeSpan.Zero));
    }

    [Fact]
    public void Store_HeldNotification_OutlivesItsDurationAndClosesOnceReleased()
    {
        var clock = new ManualTimeProvider();
        using var store = new LyraNotificationStore(clock, () => { }, 5, TimeSpan.FromSeconds(5));
        var id = store.Add("Short", LyraSeverity.Info, null, null);

        clock.Advance(TimeSpan.FromSeconds(2));
        store.Pause(id);
        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Single(store.Messages);

        store.Resume(id);
        clock.Advance(TimeSpan.FromSeconds(2.5));
        Assert.Single(store.Messages);

        clock.Advance(TimeSpan.FromSeconds(1));
        // The expiry resumes on the thread pool once its delay completes.
        Assert.True(SpinWait.SpinUntil(() => store.Messages.Count == 0, TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Service_DetailsLink_IsCarriedAndHeldToTheUriPolicy()
    {
        using var service = new LyraOverlayService();

        service.Notify("Rapport", LyraSeverity.Info, null, null, "/journal");

        Assert.Equal("/journal", Assert.Single(service.Notifications).DetailsHref);
        Assert.Throws<InvalidOperationException>(() => service.Notify("Rapport", LyraSeverity.Info, null, null, "javascript:alert(1)"));
    }

    [Fact]
    public void Notification_Tint_SpellsItsLifeInTensAndUnits()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.ShowCountdown, true)
            .Add(component => component.Duration, TimeSpan.FromSeconds(27)));

        var classes = notification.Find("article").ClassList;
        Assert.Contains("lyra-notification--tinted", classes);
        Assert.Contains("lyra-notification--t2", classes);
        Assert.Contains("lyra-notification--u7", classes);

        var round = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.ShowCountdown, true)
            .Add(component => component.Duration, TimeSpan.FromSeconds(20)));
        Assert.Contains("lyra-notification--t2", round.Find("article").ClassList);
        Assert.DoesNotContain(round.Find("article").ClassList, name => name.StartsWith("lyra-notification--u", StringComparison.Ordinal));
    }

    [Fact]
    public void Notification_CountsDownByDefault()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.Duration, TimeSpan.FromSeconds(5)));

        Assert.Contains("lyra-notification--tinted", notification.Find("article").ClassList);
        Assert.True(new LyraNotificationOptions().ShowCountdown);
        Assert.Equal(LyraNotificationPlacement.BottomEnd, new LyraNotificationOptions().Placement);
    }

    [Fact]
    public void Notification_WithoutTint_KeepsTheSurface()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.ShowCountdown, false)
            .Add(component => component.Duration, TimeSpan.FromSeconds(7)));

        Assert.DoesNotContain("lyra-notification--tinted", notification.Find("article").ClassList);
    }

    [Theory]
    [InlineData(LyraSeverity.Success, "lyra-notification--success", "m6.5 12.5 3.5 3.5 7.5-8")]
    [InlineData(LyraSeverity.Warning, "lyra-notification--warning", "M12 7v6M12 17h.01")]
    [InlineData(LyraSeverity.Danger, "lyra-notification--danger", "M8 8l8 8M16 8l-8 8")]
    [InlineData(LyraSeverity.Info, "lyra-notification--info", "M12 11v6M12 7h.01")]
    public void Notification_CarriesItsRoleMarkAndClass(LyraSeverity severity, string expectedClass, string expectedGlyph)
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.Severity, severity));

        Assert.Contains(expectedClass, notification.Find("article").ClassList);
        // The severity mark is a disc holding the glyph of the alerts, decorative: the role says it.
        var mark = notification.Find("article > span.lyra-notification__mark");
        Assert.Equal("true", mark.GetAttribute("aria-hidden"));
        Assert.Equal(expectedGlyph, mark.QuerySelector("svg.lyra-notification__glyph path")!.GetAttribute("d"));
    }

    [Fact]
    public void Notification_LongMessage_FoldsAndUnfolds()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, new string('a', 301)));

        Assert.Contains("lyra-notification--long", notification.Find("article").ClassList);
        Assert.Equal("true", notification.Find(".lyra-notification__message").GetAttribute("data-collapsed"));
        var toggle = notification.Find(".lyra-notification__more");
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));

        toggle.Click();

        Assert.Null(notification.Find(".lyra-notification__message").GetAttribute("data-collapsed"));
        Assert.Equal("true", notification.Find(".lyra-notification__more").GetAttribute("aria-expanded"));
        Assert.DoesNotContain("style=", notification.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Notification_ShortMessage_HasNothingToFold()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, new string('a', 300)));

        Assert.DoesNotContain("lyra-notification--long", notification.Find("article").ClassList);
        Assert.Empty(notification.FindAll(".lyra-notification__more"));
    }

    [Theory]
    [InlineData(2000, false)]
    [InlineData(2001, true)]
    public void Notification_DetailsLink_OnlyForAReport(int length, bool offered)
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, new string('a', length))
            .Add(component => component.DetailsHref, "/journal"));

        Assert.Equal(offered, notification.FindAll("a.lyra-notification__details").Count == 1);
    }

    [Fact]
    public void Notification_ReportsBeingHeldOnceWhilePointerAndFocusOverlap()
    {
        var changes = new List<bool>();
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Saved")
            .Add(component => component.OnHoldChange, (bool held) => changes.Add(held)));
        var article = notification.Find("article");

        article.MouseEnter();
        article.FocusIn();
        article.MouseLeave();
        Assert.Equal([true], changes);

        article.FocusOut();
        Assert.Equal([true, false], changes);
    }

    [Fact]
    public void Service_EnumerationStartedBeforeAnExpiry_SurvivesIt()
    {
        var clock = new ManualTimeProvider();
        var held = new HeldContext();
        using var overlays = new LyraOverlayService(clock);
        held.Run(() => overlays.Notify("short", duration: TimeSpan.FromMilliseconds(30)));
        using var reading = overlays.Notifications.GetEnumerator();
        Assert.True(reading.MoveNext());

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, held.Drain());

        // The render that started reading keeps the list it began with; the next one sees the expiry.
        Assert.False(reading.MoveNext());
        Assert.Empty(overlays.Notifications);
    }

    [Fact]
    public void Store_TimerDueWhileThePointerArrives_DoesNotCloseTheHeldNotification()
    {
        var clock = new ManualTimeProvider();
        var held = new HeldContext();
        using var store = new LyraNotificationStore(clock, () => { }, 5, TimeSpan.FromSeconds(5));
        var id = held.Run(() => store.Add("Short", LyraSeverity.Info, null, null));

        // The countdown ends, and its continuation waits its turn while the pointer lands on the card.
        clock.Advance(TimeSpan.FromSeconds(5));
        store.Pause(id);
        Assert.Equal(1, held.Drain());
        Assert.Single(store.Messages);

        store.Resume(id);
        Assert.Empty(store.Messages);
        // Gone already: dismissing it again changes nothing.
        Assert.False(store.Remove(id));
    }

    [Fact]
    public void Store_DisposedWhileAnExpiryIsPending_NeitherRemovesNorSignals()
    {
        var clock = new ManualTimeProvider();
        var held = new HeldContext();
        var changes = 0;
        var store = new LyraNotificationStore(clock, () => changes++, 5, TimeSpan.FromSeconds(5));
        held.Run(() => store.Add("Short", LyraSeverity.Info, null, null));
        held.Run(() => store.Add("Later", LyraSeverity.Info, null, TimeSpan.FromSeconds(60)));
        Assert.Equal(2, changes);

        clock.Advance(TimeSpan.FromSeconds(5));
        store.Dispose();
        held.Drain();
        clock.Advance(TimeSpan.FromSeconds(60));
        held.Drain();

        Assert.Equal(2, changes);
        Assert.Equal(0, clock.Pending);
        Assert.Throws<ObjectDisposedException>(() => store.Add("After", LyraSeverity.Info, null, null));
    }

    /// <summary>Holds what is posted to it until the test drains it, as a renderer queue would.</summary>
    private sealed class HeldContext : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object? State)> _posted = new();

        public override void Post(SendOrPostCallback d, object? state)
        {
            lock (_posted)
            {
                _posted.Enqueue((d, state));
            }
        }

        public T Run<T>(Func<T> action)
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                return action();
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }

        public int Drain()
        {
            var ran = 0;
            while (true)
            {
                (SendOrPostCallback Callback, object? State) next;
                lock (_posted)
                {
                    if (_posted.Count == 0)
                    {
                        return ran;
                    }

                    next = _posted.Dequeue();
                }

                next.Callback(next.State);
                ran++;
            }
        }
    }
}
