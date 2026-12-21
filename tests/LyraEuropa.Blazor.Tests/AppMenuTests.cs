using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class AppMenuTests : LyraBunitContext
{
    [Fact]
    public void Without_an_account_the_menu_offers_the_mode_and_the_theme_and_nothing_that_does_nothing()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));

        var trigger = menu.Find(".lyra-app-menu__trigger");
        Assert.Equal("Menu de l’application", trigger.GetAttribute("aria-label"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__trigger-name"));
        // No name: the trigger is its icon alone, square like every icon-only button.
        Assert.Contains("lyra-button--icon", trigger.ClassList);
        Assert.Single(menu.FindAll(".lyra-app-menu__trigger > .lyra-button__content > .lyra-icon"));
        trigger.Click();

        Assert.Empty(menu.FindAll(".lyra-app-menu__identity"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__language"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__settings"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__footer"));
        Assert.Single(menu.FindAll("div.lyra-app-menu__mode"));
        // The only radio group is the mode: three buttons, nothing else that picks.
        Assert.Single(menu.FindAll("[role=radiogroup]"));
        Assert.Equal(3, menu.FindAll("[role=radio]").Count);
        Assert.Equal("Thème", menu.Find(".lyra-app-menu__theme").TextContent.Trim());
    }

    [Fact]
    public void A_host_that_controls_the_menu_gets_no_random_button_unless_it_binds_the_theme()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));
        menu.Find(".lyra-app-menu__trigger").Click();

        Assert.Empty(menu.FindAll(".lyra-app-menu__random"));
    }

    [Fact]
    public void The_random_button_is_named_draws_another_look_each_time_and_leaves_the_menu_open()
    {
        var theme = AppearanceTestChoices.Theme("Papier");
        LyraThemePalette? palette = AppearanceTestChoices.Palette("Mono");
        LyraThemeFont? font = AppearanceTestChoices.Font("JetBrains Mono");
        LyraThemeBackdrop? backdrop = null;
        var opened = 0;
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => opened++));
        menu.Find(".lyra-app-menu__trigger").Click();

        for (var draw = 0; draw < 40; draw++)
        {
            var themeBefore = theme;
            var paletteBefore = (palette ?? LyraThemePresets.DefaultPaletteFor(theme)).Name;
            var fontBefore = (font ?? LyraThemePresets.DefaultFontFor(theme)).Name;
            var backdropBefore = (backdrop ?? LyraThemePresets.DefaultBackdropFor(theme)).Name;
            var events = (Theme: 0, Palette: 0, Font: 0, Backdrop: 0);
            menu.Render(parameters => parameters
                .Add(component => component.Preset, theme)
                .Add(component => component.Palette, palette)
                .Add(component => component.Font, font)
                .Add(component => component.Backdrop, backdrop)
                .Add(component => component.PresetChanged, value => { events.Theme++; theme = value ?? LyraThemePresets.All[0]; })
                .Add(component => component.PaletteChanged, value => { events.Palette++; palette = value; })
                .Add(component => component.FontChanged, value => { events.Font++; font = value; })
                .Add(component => component.BackdropChanged, value => { events.Backdrop++; backdrop = value; }));

            var random = menu.Find(".lyra-app-menu__theme-row > .lyra-app-menu__random");
            Assert.Equal("Tirer au hasard un thème, une palette, une police et un fond", random.GetAttribute("aria-label"));
            Assert.Equal(random.GetAttribute("aria-label"), random.GetAttribute("title"));
            Assert.Contains("lyra-button--icon", random.ClassList);
            random.Click();

            // The same draw as the window's Random button: theme, palette, font and backdrop (owner decision of 2026-11-12).
            Assert.Equal((1, 1, 1, 1), events);
            Assert.NotSame(themeBefore, theme);
            Assert.NotEqual(paletteBefore, (palette ?? LyraThemePresets.DefaultPaletteFor(theme)).Name);
            Assert.NotEqual(fontBefore, (font ?? LyraThemePresets.DefaultFontFor(theme)).Name);
            Assert.NotEqual(backdropBefore, (backdrop ?? LyraThemePresets.DefaultBackdropFor(theme)).Name);
        }

        Assert.NotEmpty(menu.FindAll(".lyra-app-menu__card"));
        Assert.Equal(0, opened);
    }

    [Fact]
    public void The_panel_takes_the_width_of_its_widest_row_instead_of_a_fixed_width()
    {
        // The width is the stylesheet's, so only a browser measures it; this pins the rule that sets it
        // (recette R-3): content-sized, with a floor, and no fixed width back on the panel.
        var body = ShippedLookTests.Body(".lyra-app-menu .lyra-popover__panel");
        Assert.Equal("max-content", ShippedLookTests.Value(body, "inline-size"));
        Assert.Equal("10rem", ShippedLookTests.Value(body, "min-inline-size"));
        Assert.DoesNotContain("20rem", body, StringComparison.Ordinal);

        // The panel keeps the popover's own cap (24rem or the viewport), which a wide host row cannot lift.
        var popover = ShippedLookTests.Body(".lyra-popover__panel");
        Assert.Contains("max-inline-size: min(24rem, calc(100vw - 2 * var(--lyra-space-md)))", popover, StringComparison.Ordinal);

        // The markup the rule sizes: the panel is still the popover's, holding one card of rows.
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.AppearanceChanged, _ => { }));
        menu.Find(".lyra-app-menu__trigger").Click();
        Assert.Single(menu.FindAll(".lyra-app-menu .lyra-popover__panel > .lyra-app-menu__card"));
    }

    [Fact]
    public void On_a_phone_the_trigger_drops_the_name_which_stays_in_the_menu()
    {
        // The width query is the stylesheet's (the browser applies it; recette R-034): the name
        // overflowed the app bar at 375 px. The trigger keeps its label, the open menu names the user.
        Assert.Matches(@"@media \(max-width: 39\.99rem\) \{ \.lyra-app-menu__trigger-name \{ display: none; \} \}", StylesheetSource.Read());

        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "admin")
            .Add(component => component.AppearanceChanged, _ => { }));
        // The accessible name starts with the shown name (WCAG 2.5.3, axe label-content-name-mismatch).
        Assert.Equal("admin, Menu de l’application", menu.Find(".lyra-app-menu__trigger").GetAttribute("aria-label"));
        Assert.Equal("Menu de l’application", menu.Find(".lyra-app-menu__trigger").GetAttribute("title"));
        // With a name, the trigger holds the user icon, the name and the chevron, and is not square.
        Assert.DoesNotContain("lyra-button--icon", menu.Find(".lyra-app-menu__trigger").ClassList);
        Assert.Equal(2, menu.FindAll(".lyra-app-menu__trigger .lyra-icon").Count);
        menu.Find(".lyra-app-menu__trigger").Click();
        Assert.Equal("admin", menu.Find(".lyra-app-menu__identity .lyra-app-menu__label").TextContent);
    }

    [Theory]
    [InlineData("jean.dupont@example.org", "JD")]
    [InlineData("Marie-Claire Dubois", "MD")]
    [InlineData("Ada Lovelace King", "AK")]
    [InlineData("admin", "A")]
    [InlineData("élodie@example.org", "É")]
    [InlineData("élodie@example.org", "É")]
    public void Initials_display_shows_the_initials_of_the_name_and_keeps_the_full_name_accessible(string userName, string initials)
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, userName)
            .Add(component => component.UserDisplay, LyraAppMenuUserDisplay.Initials)
            .Add(component => component.AppearanceChanged, _ => { }));

        var trigger = menu.Find(".lyra-app-menu__trigger");
        Assert.Equal(initials, menu.Find(".lyra-app-menu__trigger-initials").TextContent);
        Assert.Empty(menu.FindAll(".lyra-app-menu__trigger-name"));
        Assert.DoesNotContain(userName, trigger.TextContent, StringComparison.Ordinal);
        Assert.Equal($"{initials}, Menu de l’application: {userName}", trigger.GetAttribute("aria-label"));
        Assert.Equal($"Menu de l’application: {userName}", trigger.GetAttribute("title"));
        Assert.Equal(2, menu.FindAll(".lyra-app-menu__trigger .lyra-icon").Count);
        trigger.Click();
        Assert.Equal(userName, menu.Find(".lyra-app-menu__identity .lyra-app-menu__label").TextContent);
        Assert.Equal("Menu de l’application", menu.Find(".lyra-popover__panel").GetAttribute("aria-label"));
    }

    [Fact]
    public void Initials_given_by_the_host_replace_the_ones_taken_from_the_name()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "jean.dupont@example.org")
            .Add(component => component.UserDisplay, LyraAppMenuUserDisplay.Initials)
            .Add(component => component.Initials, " jpd ")
            .Add(component => component.AppearanceChanged, _ => { }));

        Assert.Equal("jpd", menu.Find(".lyra-app-menu__trigger-initials").TextContent);
    }

    [Fact]
    public void Icon_display_shows_the_user_icon_alone_square_and_keeps_the_full_name_accessible()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "jean.dupont@example.org")
            .Add(component => component.UserDisplay, LyraAppMenuUserDisplay.Icon)
            .Add(component => component.AppearanceChanged, _ => { }));

        var trigger = menu.Find(".lyra-app-menu__trigger");
        Assert.Contains("lyra-button--icon", trigger.ClassList);
        Assert.Single(menu.FindAll(".lyra-app-menu__trigger .lyra-icon"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__trigger-name, .lyra-app-menu__trigger-initials"));
        Assert.Equal("Menu de l’application: jean.dupont@example.org", trigger.GetAttribute("aria-label"));
    }

    [Fact]
    public void Initials_display_falls_back_to_the_icon_when_the_name_has_no_letter_and_changes_nothing_without_a_name()
    {
        var noLetter = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "--")
            .Add(component => component.UserDisplay, LyraAppMenuUserDisplay.Initials)
            .Add(component => component.AppearanceChanged, _ => { }));
        Assert.Contains("lyra-button--icon", noLetter.Find(".lyra-app-menu__trigger").ClassList);

        var anonymous = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserDisplay, LyraAppMenuUserDisplay.Initials)
            .Add(component => component.AppearanceChanged, _ => { }));
        Assert.Equal("Menu de l’application", anonymous.Find(".lyra-app-menu__trigger").GetAttribute("aria-label"));
        Assert.Empty(anonymous.FindAll(".lyra-app-menu__trigger-initials"));
    }

    [Fact]
    public void Name_display_stays_the_default_and_its_accessible_name_starts_with_the_shown_name()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "admin")
            .Add(component => component.AppearanceChanged, _ => { }));

        Assert.Equal(LyraAppMenuUserDisplay.Name, menu.Instance.UserDisplay);
        Assert.Equal("admin", menu.Find(".lyra-app-menu__trigger-name").TextContent);
        Assert.Equal("admin, Menu de l’application", menu.Find(".lyra-app-menu__trigger").GetAttribute("aria-label"));
    }

    [Fact]
    public void Every_row_shows_once_the_host_gives_what_it_needs_in_the_order_of_the_standard()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.UserName, "admin")
            .Add(component => component.Role, "Admin")
            .WithFlaggedFrenchAndEnglish()
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { })
            .Add(component => component.OnSettingsOpen, () => { })
            .Add(component => component.Version, "Boutique v0.4.0")
            .Add(component => component.OnSignOut, () => { })
            .AddChildContent("<div class=\"host-row\">Organisation</div>"));

        Assert.Equal("admin", menu.Find(".lyra-app-menu__trigger-name").TextContent);
        menu.Find(".lyra-app-menu__trigger").Click();

        var card = menu.Find(".lyra-app-menu__card");
        var order = card.Children.Select(row => row.ClassList.FirstOrDefault(name => name.StartsWith("lyra-app-menu__", StringComparison.Ordinal) && name != "lyra-app-menu__row" && name != "lyra-app-menu__item") ?? row.ClassName ?? string.Empty).ToArray();
        Assert.Equal("Admin", menu.Find(".lyra-app-menu__identity .lyra-badge").TextContent.Trim());
        Assert.Equal("Organisation", menu.Find(".lyra-app-menu__extra .host-row").TextContent);
        Assert.Equal("flags/fr.svg", menu.Find(".lyra-app-menu__flag").GetAttribute("src"));
        Assert.Equal("Boutique v0.4.0", menu.Find(".lyra-app-menu__version").TextContent);
        Assert.Equal("Déconnexion", menu.Find(".lyra-app-menu__sign-out").TextContent.Trim());
        // Signing out wears the theme's main colour, its icon kept (recette R-31).
        Assert.Contains("lyra-button--primary", menu.Find(".lyra-app-menu__sign-out").ClassList);
        Assert.Single(menu.FindAll(".lyra-app-menu__sign-out .lyra-icon"));
        Assert.Equal("Paramètres", menu.Find(".lyra-app-menu__settings").TextContent.Trim());
        Assert.Equal("lyra-app-menu__identity", order[0]);
        Assert.Equal("lyra-app-menu__extra", order[1]);
        Assert.Equal("lyra-app-menu__footer", order[^1]);
    }

    [Fact]
    public void The_deployment_moment_is_the_tooltip_of_the_version_reached_by_tab_too()
    {
        var deployedAt = new DateTimeOffset(2026, 11, 27, 18, 20, 0, TimeSpan.Zero);
        var menu = RenderOpenFooter(footer => footer
            .Add(component => component.Version, "Boutique v0.4.0")
            .Add(component => component.DeployedAt, deployedAt));

        var local = TimeZoneInfo.ConvertTime(deployedAt, TimeZoneInfo.Local);
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var expected = $"Déployé le {local.ToString("d", culture)} à {local.ToString("t", culture)}";
        var trigger = menu.Find(".lyra-app-menu__footer .lyra-tooltip__trigger");
        Assert.Equal("Boutique v0.4.0", trigger.QuerySelector(".lyra-app-menu__version")!.TextContent);
        Assert.Equal("0", trigger.GetAttribute("tabindex"));
        var tooltip = menu.Find($"#{trigger.GetAttribute("aria-describedby")}");
        Assert.Equal("tooltip", tooltip.GetAttribute("role"));
        Assert.Equal(expected, tooltip.TextContent);
    }

    [Fact]
    public void The_deployment_moment_is_shown_in_the_time_zone_given_not_the_process_one()
    {
        // A zone no machine runs in, so the expected text cannot come from the process's own zone.
        var offset = new TimeSpan(13, 45, 0);
        var zone = TimeZoneInfo.CreateCustomTimeZone("LyraTest+13:45", offset, "LyraTest+13:45", "LyraTest+13:45");
        var deployedAt = new DateTimeOffset(2026, 11, 27, 18, 20, 0, TimeSpan.Zero);
        Assert.NotEqual(offset, TimeZoneInfo.Local.GetUtcOffset(deployedAt));
        var menu = RenderOpenFooter(footer => footer
            .Add(component => component.Version, "Boutique v0.4.0")
            .Add(component => component.DeployedAt, deployedAt)
            .Add(component => component.TimeZone, zone));

        // 18:20 UTC is 08:05 the next morning at +13:45.
        var shown = new DateTimeOffset(2026, 11, 28, 8, 5, 0, offset);
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var trigger = menu.Find(".lyra-app-menu__footer .lyra-tooltip__trigger");
        var tooltip = menu.Find($"#{trigger.GetAttribute("aria-describedby")}");
        Assert.Equal($"Déployé le {shown.ToString("d", culture)} à {shown.ToString("t", culture)}", tooltip.TextContent);
    }

    [Fact]
    public void Without_a_deployment_moment_the_version_has_no_tooltip()
    {
        var menu = RenderOpenFooter(footer => footer.Add(component => component.Version, "Boutique v0.4.0"));

        Assert.Equal("Boutique v0.4.0", menu.Find(".lyra-app-menu__version").TextContent);
        Assert.Empty(menu.FindAll(".lyra-app-menu__footer .lyra-tooltip"));
        Assert.Empty(menu.FindAll(".lyra-app-menu__footer [tabindex]"));
    }

    [Fact]
    public void A_deployment_moment_without_a_version_shows_nothing()
    {
        var menu = RenderOpenFooter(footer => footer
            .Add(component => component.DeployedAt, DateTimeOffset.UnixEpoch)
            .Add(component => component.OnSignOut, () => { }));

        Assert.Empty(menu.FindAll(".lyra-app-menu__footer .lyra-tooltip"));
        Assert.Empty(menu.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void The_language_row_needs_two_languages_and_hides_the_flag_unless_asked()
    {
        var single = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.Languages, [new LyraAppMenuLanguage("fr", "Français", "flags/fr.svg")])
            .Add(component => component.Language, "fr")
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));
        single.Find(".lyra-app-menu__trigger").Click();
        Assert.Empty(single.FindAll(".lyra-app-menu__language"));

        string? picked = null;
        var two = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.Languages, [new LyraAppMenuLanguage("fr", "Français", "flags/fr.svg"), new LyraAppMenuLanguage("en", "English")])
            .Add(component => component.Language, "fr")
            .Add(component => component.LanguageChanged, code => picked = code)
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));
        two.Find(".lyra-app-menu__trigger").Click();
        Assert.Empty(two.FindAll(".lyra-app-menu__flag"));
        // The drop-down posts the index of its option, as every LyraDropDown does.
        two.Find("select.lyra-app-menu__language").Change("1");
        Assert.Equal("en", picked);
    }

    [Fact]
    public void The_mode_is_raised_and_the_theme_and_sign_out_close_the_menu_first()
    {
        LyraAppearance? mode = null;
        var events = new List<string>();
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Light)
            .Add(component => component.AppearanceChanged, value => mode = value)
            .Add(component => component.OnThemeOpen, () => events.Add("theme"))
            .Add(component => component.OnSignOut, () => events.Add("sign-out"))
            .Add(component => component.OpenChanged, open => events.Add(open ? "open" : "closed")));

        menu.Find(".lyra-app-menu__trigger").Click();
        // One click on "Sombre" raises dark, without passing through system.
        menu.Find(".lyra-app-menu__mode [role=radio][aria-label=Sombre]").Click();
        Assert.Equal(LyraAppearance.Dark, mode);

        menu.Find(".lyra-app-menu__theme").Click();
        Assert.Equal(["open", "closed", "theme"], events);
        Assert.Empty(menu.FindAll(".lyra-app-menu__card"));

        menu.Find(".lyra-app-menu__trigger").Click();
        menu.Find(".lyra-app-menu__sign-out").Click();
        Assert.Equal(["open", "closed", "theme", "open", "closed", "sign-out"], events);
    }

    [Fact]
    public void A_dark_only_theme_fixes_the_mode_on_dark_and_says_why()
    {
        LyraAppearance? mode = null;
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Light)
            .Add(component => component.Preset, (LyraThemePresets.All[0] with { DarkOnly = true }))
            .Add(component => component.AppearanceChanged, value => mode = value)
            .Add(component => component.OnThemeOpen, () => { }));
        menu.Find(".lyra-app-menu__trigger").Click();

        var group = menu.Find(".lyra-app-menu__mode [role=radiogroup]");
        Assert.Equal("Ce thème est toujours sombre", group.GetAttribute("title"));
        Assert.Equal("true", group.GetAttribute("aria-disabled"));
        var radios = menu.FindAll(".lyra-app-menu__mode [role=radio]");
        Assert.Equal(3, radios.Count);
        Assert.All(radios, radio => Assert.True(radio.HasAttribute("disabled")));
        Assert.Equal(["false", "true", "false"], radios.Select(radio => radio.GetAttribute("aria-checked")));
        radios[0].Click();
        Assert.Null(mode);
    }

    [Theory]
    [InlineData(LyraAppearance.Light, "Clair", 0)]
    [InlineData(LyraAppearance.Dark, "Sombre", 1)]
    [InlineData(LyraAppearance.System, "Système", 2)]
    public void Each_mode_button_raises_its_own_mode_in_one_click_whatever_the_mode_in_force(LyraAppearance target, string name, int position)
    {
        foreach (var current in new[] { LyraAppearance.Light, LyraAppearance.Dark, LyraAppearance.System })
        {
            LyraAppearance? mode = null;
            var menu = Render<LyraAppMenu>(parameters => parameters
                .Add(component => component.Appearance, current)
                .Add(component => component.AppearanceChanged, value => mode = value)
                .Add(component => component.OnThemeOpen, () => { }));
            menu.Find(".lyra-app-menu__trigger").Click();

            var radio = menu.FindAll(".lyra-app-menu__mode [role=radio]")[position];
            Assert.Equal(name, radio.GetAttribute("aria-label"));
            radio.Click();

            Assert.Equal(target, mode);
        }
    }

    [Theory]
    [InlineData(".lyra-app-menu__mode > .lyra-app-menu__label")]
    [InlineData(".lyra-app-menu__mode > .lyra-icon")]
    [InlineData(".lyra-app-menu__mode")]
    public void A_click_on_the_mode_row_outside_the_buttons_steps_light_dark_system_light(string target)
    {
        var modes = new List<LyraAppearance>();
        var menu = RenderOpenModeMenu(LyraAppearance.Light, modes);

        foreach (var shown in new[] { LyraAppearance.Light, LyraAppearance.Dark, LyraAppearance.System })
        {
            menu.Render(parameters => parameters.Add(component => component.Appearance, shown));
            menu.Find(target).Click();
        }

        Assert.Equal([LyraAppearance.Dark, LyraAppearance.System, LyraAppearance.Light], modes);
    }

    [Fact]
    public void The_mode_row_is_one_tab_stop_a_page_key_turns_Enter_and_Space_into_its_click()
    {
        var modes = new List<LyraAppearance>();
        var menu = RenderOpenModeMenu(LyraAppearance.Dark, modes);

        // keys.js answers Enter and Space on the focused element marked data-lyra-key-button (and only
        // there: the radios inside are native buttons) with a click, which is the cycle above.
        var row = menu.Find("div.lyra-app-menu__mode");
        Assert.Equal("group", row.GetAttribute("role"));
        Assert.Equal("Passer au mode suivant", row.GetAttribute("aria-label"));
        Assert.Equal("0", row.GetAttribute("tabindex"));
        Assert.True(row.HasAttribute("data-lyra-key-button"));
        // The radio group stays its own single tab stop (the one in force), the other radios are out of the order.
        Assert.Equal(["-1", "0", "-1"], row.QuerySelectorAll("[role=radio]").Select(radio => radio.GetAttribute("tabindex")));
        Assert.Equal("radiogroup", row.QuerySelector("[data-lyra-roving]")!.GetAttribute("role"));
        Assert.False(row.QuerySelector("[role=radiogroup]")!.HasAttribute("data-lyra-key-button"));

        row.Click();
        Assert.Equal([LyraAppearance.System], modes);
    }

    [Fact]
    public void A_click_on_a_mode_button_selects_that_mode_once_and_does_not_step_the_row()
    {
        var modes = new List<LyraAppearance>();
        var menu = RenderOpenModeMenu(LyraAppearance.Light, modes);

        menu.Find(".lyra-app-menu__mode [role=radio][aria-label=Système]").Click();

        Assert.Equal([LyraAppearance.System], modes);
    }

    [Fact]
    public void A_dark_only_theme_leaves_the_mode_row_out_of_the_tab_order_and_inert()
    {
        var modes = new List<LyraAppearance>();
        var menu = RenderOpenModeMenu(LyraAppearance.Light, modes, LyraThemePresets.All[0] with { DarkOnly = true });

        var row = menu.Find("div.lyra-app-menu__mode");
        Assert.False(row.HasAttribute("tabindex"));
        Assert.False(row.HasAttribute("data-lyra-key-button"));
        Assert.Equal("true", row.GetAttribute("aria-disabled"));
        row.Click();

        Assert.Empty(modes);
    }

    [Fact]
    public void The_mode_row_is_a_label_then_three_joined_icon_buttons_in_one_radio_group()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Dark)
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));
        menu.Find(".lyra-app-menu__trigger").Click();

        var row = menu.Find("div.lyra-app-menu__mode");
        Assert.Empty(menu.FindAll("button.lyra-app-menu__mode"));
        Assert.Equal("Mode", row.QuerySelector(".lyra-app-menu__label")!.TextContent);
        // The label comes first and the group closes the row, so the buttons sit at its end.
        Assert.Same(row.QuerySelector(".lyra-app-menu__label")!.NextElementSibling, row.QuerySelector("[role=radiogroup]"));
        Assert.Same(row.LastElementChild, row.QuerySelector("[role=radiogroup]"));

        var group = row.QuerySelector("[role=radiogroup]")!;
        Assert.Equal("Mode", group.GetAttribute("aria-label"));
        // The arrows are the page keys' (keys.js moves and picks inside a data-lyra-roving group).
        Assert.True(group.HasAttribute("data-lyra-roving"));
        Assert.Contains("lyra-appearance-window__modes", group.ClassList);
        var radios = group.QuerySelectorAll("button[role=radio]");
        Assert.Equal(["Clair", "Sombre", "Système"], radios.Select(radio => radio.GetAttribute("aria-label")));
        Assert.Equal(["false", "true", "false"], radios.Select(radio => radio.GetAttribute("aria-checked")));
        Assert.Equal(["-1", "0", "-1"], radios.Select(radio => radio.GetAttribute("tabindex")));
        Assert.Equal(["lyra-button--secondary", "lyra-button--primary", "lyra-button--secondary"],
            radios.Select(radio => radio.ClassList.Single(name => name is "lyra-button--primary" or "lyra-button--secondary")));
        Assert.All(radios, radio => Assert.False(radio.HasAttribute("disabled")));
        // Icon only: no text inside the buttons.
        Assert.All(radios, radio => Assert.Empty(radio.TextContent.Trim()));
    }

    [Fact]
    public void The_language_row_is_one_native_list_stretched_over_the_whole_row()
    {
        var menu = Render<LyraAppMenu>(parameters => parameters
            .WithFlaggedFrenchAndEnglish()
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { }));
        menu.Find(".lyra-app-menu__trigger").Click();

        // One actionable element in the row, named "Langue"; the icon, the label and the flag are not. The button
        // inside the select is its own closed face (LyraDropDown, appearance: base-select), part of that one list.
        var row = menu.Find(".lyra-app-menu__language-row");
        var actionable = row.QuerySelectorAll("button:not(select > .lyra-drop-down__face), a, select, input, [role], [tabindex]");
        Assert.Single(row.QuerySelectorAll("select > .lyra-drop-down__face"));
        Assert.Single(actionable);
        Assert.Equal("select", actionable[0].LocalName);
        Assert.Equal("Langue", actionable[0].GetAttribute("aria-label"));

        // The stylesheet lays the list over the row, and lets the click through the rest: sized to its value at the
        // end of the row (the language stands at the end, as the mode buttons above it), plus a start padding as wide
        // as the row, which the row clips.
        var list = ShippedLookTests.Body(".lyra-app-menu .lyra-app-menu__language-row > select.lyra-app-menu__language.lyra-input");
        Assert.Equal("absolute", ShippedLookTests.Value(list, "position"));
        Assert.Equal("auto 0", ShippedLookTests.Value(list, "inset-inline"));
        Assert.Equal("content", ShippedLookTests.Value(list, "field-sizing"));
        Assert.Equal("100% var(--lyra-space-md)", ShippedLookTests.Value(list, "padding-inline"));
        Assert.Equal("100%", ShippedLookTests.Value(list, "block-size"));
        var languageRow = ShippedLookTests.Body(".lyra-app-menu__language-row");
        Assert.Equal("clip", ShippedLookTests.Value(languageRow, "overflow"));
        // The open list hangs from the row, not from the list box that starts before it.
        Assert.Equal("--lyra-app-menu-language", ShippedLookTests.Value(languageRow, "anchor-name"));
        Assert.Equal("--lyra-app-menu-language", ShippedLookTests.Value(
            ShippedLookTests.Body(".lyra-app-menu .lyra-app-menu__language-row > select.lyra-app-menu__language.lyra-input::picker(select)"), "position-anchor"));
        Assert.Equal("var(--lyra-focus-ring-inset)", ShippedLookTests.Value(
            ShippedLookTests.Body(".lyra-app-menu__language-row:has(> select.lyra-app-menu__language:focus-visible)::after"), "box-shadow"));
        Assert.Equal("none", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-app-menu__language-row > :is(.lyra-icon, .lyra-app-menu__label, .lyra-app-menu__flag)"), "pointer-events"));
    }

    /// <summary>Renders the menu with the appearance and theme rows plus <paramref name="footer"/>, then opens it.</summary>
    private IRenderedComponent<LyraAppMenu> RenderOpenFooter(Action<ComponentParameterCollectionBuilder<LyraAppMenu>> footer)
    {
        var menu = Render<LyraAppMenu>(parameters => footer(parameters
            .Add(component => component.AppearanceChanged, _ => { })
            .Add(component => component.OnThemeOpen, () => { })));
        menu.Find(".lyra-app-menu__trigger").Click();
        return menu;
    }

    /// <summary>The menu, opened, showing <paramref name="appearance"/> (and <paramref name="preset"/> when given), recording every mode it raises.</summary>
    private IRenderedComponent<LyraAppMenu> RenderOpenModeMenu(LyraAppearance appearance, List<LyraAppearance> modes, LyraThemePreset? preset = null)
    {
        var menu = Render<LyraAppMenu>(parameters =>
        {
            parameters
                .Add(component => component.Appearance, appearance)
                .Add(component => component.AppearanceChanged, value => modes.Add(value))
                .Add(component => component.OnThemeOpen, () => { });
            if (preset is not null)
            {
                parameters.Add(component => component.Preset, preset);
            }
        });
        menu.Find(".lyra-app-menu__trigger").Click();
        return menu;
    }
}
