using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The overlays at their edges: a host that trades its own service for the host's, menus locked or asked
/// with other keys, a notification of a few seconds without a close button, dialogs closed when none is
/// open, a notification held while read, a popover closed by code or dismissed twice, and the tooltip
/// scripts released on a lost circuit or while they load.
/// </summary>
public sealed class OverlaysEdgeTests : LyraBunitContext
{
    [Fact]
    public void Host_KeepsItsOwnService_ThenTakesTheOneGiven()
    {
        var host = Render<LyraComponentsHost>(parameters => parameters.AddChildContent("Application"));
        host.Render(parameters => parameters.AddChildContent("Application encore"));

        using var service = new LyraOverlayService(TimeProvider.System);
        host.Render(parameters => parameters.Add(component => component.OverlayService, service));
        service.Notify("Bonjour");

        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-notification")));
    }

    [Fact]
    public void Menus_LockedOrAskedWithOtherKeys_StayClosed()
    {
        JSInterop.SetupModule(LyraModules.Focus).Mode = JSRuntimeMode.Loose;
        var opened = new List<bool>();
        var context = Render<LyraContextMenu>(parameters => parameters
            .Add(component => component.Disabled, true)
            .Add(component => component.OpenChanged, open => opened.Add(open))
            .Add(component => component.TriggerContent, builder => builder.AddContent(0, "zone"))
            .AddChildContent("menu"));
        context.Find(".lyra-context-menu").KeyDown(new KeyboardEventArgs { Key = "F10", ShiftKey = true });
        context.Find(".lyra-context-menu").KeyDown(new KeyboardEventArgs { Key = "F10" });

        var overflow = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.OpenChanged, open => opened.Add(open))
            .AddChildContent("menu"));
        overflow.Find(".lyra-overflow-menu__trigger").KeyDown("Enter");
        overflow.Find(".lyra-overflow-menu__trigger").KeyDown("ArrowDown");
        overflow.Find(".lyra-overflow-menu__trigger").KeyDown("ArrowDown");

        var locked = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.Disabled, true)
            .Add(component => component.OpenChanged, open => opened.Add(open))
            .AddChildContent("menu"));
        locked.Find(".lyra-overflow-menu__trigger").KeyDown("ArrowDown");

        Assert.Equal([true], opened);
    }

    [Fact]
    public void Notification_OfAFewSeconds_WithoutCloseButton_AndAnActionTextAlone()
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Duration, TimeSpan.FromSeconds(4))
            .Add(component => component.Dismissible, false)
            .Add(component => component.ActionText, "Annuler")
            .Add(component => component.Message, "Enregistré"));

        Assert.Contains("lyra-notification--u4", notification.Find(".lyra-notification").ClassList);
        Assert.DoesNotContain(notification.Find(".lyra-notification").ClassList, name => System.Text.RegularExpressions.Regex.IsMatch(name, @"^lyra-notification--t\d+$"));
        Assert.Empty(notification.FindAll(".lyra-notification__dismiss"));
        Assert.Empty(notification.FindAll(".lyra-notification__action"));
    }

    [Fact]
    public void Service_ClosingWhenNoDialogIsOpen_ChangesNothing()
    {
        using var service = new LyraOverlayService();
        var changes = 0;
        service.Changed += () => changes++;

        service.CloseDialog();
        service.CloseDialog("résultat");

        Assert.Equal(0, changes);
        Assert.Null(service.Dialog);
    }

    [Fact]
    public void HostedNotification_IsHeldWhileThePointerIsOnIt()
    {
        var clock = new ManualTimeProvider();
        using var service = new LyraOverlayService(clock, defaultNotificationDuration: TimeSpan.FromSeconds(5));
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, service));
        service.Notify("Lu lentement");
        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-notification")));

        host.Find(".lyra-notification").MouseEnter();
        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Single(service.Notifications);
        host.Find(".lyra-notification").MouseLeave();
        clock.Advance(TimeSpan.FromSeconds(10));

        host.WaitForAssertion(() => Assert.Empty(service.Notifications));
    }

    [Fact]
    public async Task Popover_ClosedByCode_DismissedTwice_AndReleasedOnALostCircuit()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["detachPopover"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var popover = Render<LyraPopover>(parameters => parameters.Add(component => component.Label, "Filtres").AddChildContent("panneau"));

        popover.Find("button").Click();
        Assert.Contains("attachPopover", runtime.Module.Calls);
        await popover.InvokeAsync(popover.Instance.CloseAsync);
        await popover.InvokeAsync(() => popover.Instance.OnDismissRequestedAsync(fromKeyboard: true));
        popover.Find("button").Click();
        await popover.Instance.DisposeAsync();

        Assert.Equal(["attachPopover", "detachPopover", "attachPopover", "detachPopover"], runtime.Module.Calls);
    }

    [Fact]
    public async Task TitleTooltips_RenderedAgain_InstallOnce_AndLeaveQuietlyOnALostCircuit()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["uninstallTitleTooltips"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var tooltips = Render<LyraTitleTooltips>();
        tooltips.Render();

        await tooltips.Instance.DisposeAsync();

        Assert.Equal(["installTitleTooltips", "uninstallTitleTooltips"], runtime.Module.Calls);
    }

    [Fact]
    public async Task TitleTooltipsGoneWhileTheirScriptLoads_ReleaseItOnArrival()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var tooltips = Render<LyraTitleTooltips>();

        await tooltips.Instance.DisposeAsync();
        await runtime.ReleaseHeldImportAsync();

        Assert.Empty(runtime.Module.Calls);
    }

    [Fact]
    public async Task TooltipScript_ReleasedBeforeInstallOrOnALostCircuit_IsQuiet()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        await new LyraTooltipInterop(runtime).DisposeAsync();

        var installed = new LyraTooltipInterop(runtime);
        await installed.EnsureInstalledAsync();
        await installed.DisposeAsync();

        Assert.Equal(["install"], runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public async Task TooltipScript_AFailedInstall_IsNotKept_TheNextTooltipTriesAgain()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["install"] = new JSException("réseau perdu");
        var installed = new LyraTooltipInterop(runtime);

        await Assert.ThrowsAsync<JSException>(installed.EnsureInstalledAsync);
        runtime.Module.CallFailures.Remove("install");
        await installed.EnsureInstalledAsync();
        await installed.EnsureInstalledAsync();

        // The failed script is released, the retry imports it again, and a success is kept.
        Assert.Equal(["install", "install"], runtime.Module.Calls);
    }

    [Fact]
    public async Task TooltipScript_RemovedWhileItsImportRuns_IsReleasedOnArrival()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        var installed = new LyraTooltipInterop(runtime);

        var installing = installed.EnsureInstalledAsync();
        await installed.DisposeAsync();
        runtime.PendingImport.SetResult(runtime.Module);
        await installing;

        Assert.Empty(runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tooltip_WhoseScriptCannotLoad_StillRenders_AndTheNextOneTriesAgain(bool lostCircuit)
    {
        Exception failure = lostCircuit ? new JSDisconnectedException("perdu") : new JSException("import refusé");
        var module = JSInterop.SetupModule(LyraModules.Tooltip);
        var install = module.SetupVoid("install");
        install.SetException(failure);

        var first = Render<LyraTooltip>(parameters => parameters.Add(component => component.Text, "Aide").AddChildContent("?"));
        var second = Render<LyraTooltip>(parameters => parameters.Add(component => component.Text, "Autre aide").AddChildContent("!"));

        Assert.Equal("Aide", first.Find("[role=tooltip]").TextContent);
        Assert.Equal("Autre aide", second.Find("[role=tooltip]").TextContent);
        Assert.Equal(2, module.Invocations["install"].Count);
    }

    [Fact]
    public void Tooltip_PreviewOfAnEarlySpace_IsCutAtTheLimit()
    {
        var tooltip = Render<LyraTooltip>(parameters => parameters
            .Add(component => component.Text, "Un mot-tres-long-sans-espace-qui-depasse")
            .Add(component => component.CompactLength, 12)
            .AddChildContent("?"));

        Assert.Equal("Un mot-tres-…", tooltip.Find(".lyra-tooltip__text").TextContent);
    }
}
