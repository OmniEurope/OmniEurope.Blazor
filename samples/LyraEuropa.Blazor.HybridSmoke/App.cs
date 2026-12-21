using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.Localization;
using LyraEuropa.Blazor.HybridSmoke.Resources;

namespace LyraEuropa.Blazor.HybridSmoke;

public sealed class App(IStringLocalizer<HybridSmokeStrings> text) : Application
{
    protected override Window CreateWindow(IActivationState? activationState) => new(new MainPage(text));
}
