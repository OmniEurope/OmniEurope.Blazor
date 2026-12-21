
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The mode picker, one source for the application menu and the appearance window: a radio group of
/// three icon-only buttons joined (light, dark, system), the one in force <see cref="LyraButtonVariant.Primary"/>
/// and read by <c>aria-checked</c>, a single tab stop on it, and the arrows of <c>data-lyra-roving</c> moving
/// and picking the mode. A theme drawn in one mode only disables the three and says why on the group.
/// </summary>
internal static class AppearanceModeGroup
{
    /// <summary>The mode buttons in the order they are drawn.</summary>
    internal static readonly LyraAppearance[] Modes = [LyraAppearance.Light, LyraAppearance.Dark, LyraAppearance.System];

    internal static LyraIconName Icon(LyraAppearance mode) => mode switch
    {
        LyraAppearance.Light => LyraIconName.ThemeLight,
        LyraAppearance.Dark => LyraIconName.ThemeDark,
        _ => LyraIconName.ThemeSystem
    };

    /// <summary>The localized name of a mode.</summary>
    internal static string Name(LyraAppearance mode, Func<string, string> localize) => localize(mode switch
    {
        LyraAppearance.Light => "AppearanceLight",
        LyraAppearance.Dark => "AppearanceDark",
        _ => "AppearanceSystem"
    });

    /// <summary>The group, ready to be rendered inside a row.</summary>
    /// <param name="receiver">The component that renders it: the click handlers re-render it.</param>
    /// <param name="shown">The mode in force (the fixed mode of a dark-only theme).</param>
    /// <param name="fixedMode">Whether a theme drawn in one mode only fixes the mode: the three buttons are disabled.</param>
    /// <param name="localize">The localizer of the component.</param>
    /// <param name="pick">Raised with the mode picked.</param>
    internal static RenderFragment Render(object receiver, LyraAppearance shown, bool fixedMode, Func<string, string> localize, Func<LyraAppearance, Task> pick) => builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "lyra-appearance-window__modes");
        builder.AddAttribute(2, "role", "radiogroup");
        builder.AddAttribute(3, "data-lyra-roving", true);
        builder.AddAttribute(4, "aria-label", localize("SettingsMode"));
        builder.AddAttribute(5, "aria-disabled", fixedMode ? "true" : null);
        builder.AddAttribute(6, "title", fixedMode ? localize("SettingsDarkOnly") : null);
        // A click inside the group is the buttons': it does not reach a row that steps to the next mode.
        builder.AddEventStopPropagationAttribute(7, "onclick", true);
        foreach (var mode in Modes)
        {
            AddButton(builder, receiver, mode, shown, fixedMode, Name(mode, localize), pick);
        }

        builder.CloseElement();
    };

    private static void AddButton(RenderTreeBuilder builder, object receiver, LyraAppearance mode, LyraAppearance shown, bool fixedMode, string name, Func<LyraAppearance, Task> pick)
    {
        var selected = mode == shown;
        builder.OpenComponent<LyraButton>(8);
        builder.SetKey(mode);
        builder.AddComponentParameter(9, nameof(LyraButton.Variant), selected ? LyraButtonVariant.Primary : LyraButtonVariant.Secondary);
        builder.AddComponentParameter(10, nameof(LyraButton.Class), "lyra-appearance-window__mode");
        builder.AddComponentParameter(11, nameof(LyraButton.Disabled), fixedMode);
        builder.AddComponentParameter(12, nameof(LyraButton.Label), name);
        builder.AddComponentParameter(13, "title", name);
        builder.AddComponentParameter(14, "role", "radio");
        builder.AddComponentParameter(15, "aria-checked", selected ? "true" : "false");
        builder.AddComponentParameter(16, "tabindex", selected ? "0" : "-1");
        builder.AddComponentParameter(17, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(receiver, () => pick(mode)));
        builder.AddComponentParameter(18, nameof(LyraButton.Icon), (RenderFragment)(icon =>
        {
            icon.OpenComponent<LyraIcon>(0);
            icon.AddComponentParameter(1, nameof(LyraIcon.Name), Icon(mode));
            icon.CloseComponent();
        }));
        builder.CloseComponent();
    }
}
