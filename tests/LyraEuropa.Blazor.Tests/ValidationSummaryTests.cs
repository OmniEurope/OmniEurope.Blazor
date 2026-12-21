using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraValidationSummary over a real edit context and a real message store: the title agrees with the
/// number of errors in the language of the page, nothing is drawn without an error or when the host hides
/// the summary, the host's position picks which slot draws, and the summary follows the context.
/// </summary>
public sealed class ValidationSummaryTests : LyraBunitContext
{
    private sealed class Model
    {
        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
    }

    private readonly EditContext _context;
    private readonly ValidationMessageStore _store;

    public ValidationSummaryTests()
    {
        _context = new EditContext(new Model());
        _store = new ValidationMessageStore(_context);
    }

    private IRenderedComponent<ValidationSummaryTestHost> RenderHost(LyraValidationSummaryPosition position = LyraValidationSummaryPosition.Bottom, string? title = null)
        => Render<ValidationSummaryTestHost>(parameters => parameters
            .Add(host => host.Context, _context)
            .Add(host => host.Position, position)
            .Add(host => host.Title, title));

    private Task Raise(IRenderedComponent<ValidationSummaryTestHost> host, params (string Field, string Message)[] errors)
        => host.InvokeAsync(() =>
        {
            _store.Clear();
            foreach (var (field, message) in errors)
            {
                _store.Add(_context.Field(field), message);
            }

            _context.NotifyValidationStateChanged();
        });

    private static readonly (string Field, string Message) NameRequired = (nameof(Model.Name), "The name is required.");

    private static readonly (string Field, string Message) EmailInvalid = (nameof(Model.Email), "The address is invalid.");

    private static string TitleOf(IRenderedComponent<ValidationSummaryTestHost> host) => host.Find(".lyra-alert__title").TextContent;

    private static T InCulture<T>(string language, Func<T> read) => CultureSwitch.InCulture(language, read);

    [Theory]
    [InlineData(1, "1 error to correct")]
    [InlineData(2, "2 errors to correct")]
    public async Task One_error_gets_the_singular_title_and_several_errors_the_plural_one(int count, string title)
    {
        var host = InCulture("en", () => RenderHost());

        await InCulture("en", () => Raise(host, [.. new[] { NameRequired, EmailInvalid }.Take(count)]));

        Assert.Equal(title, TitleOf(host));
    }

    [Theory]
    [InlineData("fr", 1, "1 erreur à corriger")]
    [InlineData("fr", 2, "2 erreurs à corriger")]
    [InlineData("pl", 1, "1 błąd do poprawienia")]
    [InlineData("pl", 3, "3 błędy do poprawienia")]
    [InlineData("pl", 5, "5 błędów do poprawienia")]
    [InlineData("de", 2, "2 Fehler zu korrigieren")]
    public async Task The_title_agrees_with_the_count_in_the_language_of_the_page(string language, int count, string expected)
    {
        var host = InCulture(language, () => RenderHost());
        var errors = Enumerable.Range(0, count).Select(index => (nameof(Model.Name), $"Error {index}")).ToArray();

        await InCulture(language, () => Raise(host, errors));

        Assert.Equal(expected, TitleOf(host));
    }

    [Fact]
    public void Nothing_is_drawn_without_an_error()
    {
        var host = RenderHost();

        Assert.Empty(host.FindAll(".lyra-alert"));
        Assert.Empty(host.FindAll(".lyra-validation-summary"));
    }

    [Theory]
    [InlineData(LyraValidationSummaryPosition.Top)]
    [InlineData(LyraValidationSummaryPosition.Bottom)]
    [InlineData(LyraValidationSummaryPosition.Hidden)]
    public async Task Only_one_slot_draws_and_hidden_draws_none(LyraValidationSummaryPosition position)
    {
        var host = RenderHost(position);

        await Raise(host, NameRequired);

        Assert.Equal(position == LyraValidationSummaryPosition.Hidden ? 0 : 1, host.FindAll(".lyra-validation-summary").Count);
    }

    [Fact]
    public async Task Top_draws_before_the_fields()
    {
        var host = RenderHost(LyraValidationSummaryPosition.Top);

        await Raise(host, NameRequired);

        var form = host.Find("form");
        Assert.Contains("lyra-validation-summary", form.FirstElementChild!.ClassName);
        Assert.Equal("test-fields", form.FirstElementChild.NextElementSibling!.ClassName);
    }

    [Fact]
    public async Task Bottom_draws_after_the_fields_just_above_the_actions()
    {
        var host = RenderHost(LyraValidationSummaryPosition.Bottom);

        await Raise(host, NameRequired);

        var actions = host.Find(".lyra-form-actions");
        var summary = actions.PreviousElementSibling!;
        Assert.Contains("lyra-validation-summary", summary.ClassName);
        Assert.Equal("test-fields", summary.PreviousElementSibling!.ClassName);
    }

    [Fact]
    public async Task Every_message_is_listed_in_order_inside_a_danger_alert()
    {
        var host = RenderHost();

        await Raise(host, NameRequired, EmailInvalid);

        var alert = host.Find(".lyra-validation-summary");
        Assert.Contains("lyra-alert--danger", alert.ClassName);
        Assert.Equal(["The name is required.", "The address is invalid."], host.FindAll(".lyra-validation-summary li").Select(item => item.TextContent));
    }

    [Fact]
    public async Task Fixing_an_error_updates_the_title_and_the_last_fix_removes_the_alert()
    {
        var host = InCulture("en", () => RenderHost());
        await InCulture("en", () => Raise(host, NameRequired, EmailInvalid));
        Assert.Equal("2 errors to correct", TitleOf(host));

        await InCulture("en", () => Raise(host, EmailInvalid));
        Assert.Equal("1 error to correct", TitleOf(host));
        Assert.Equal(["The address is invalid."], host.FindAll(".lyra-validation-summary li").Select(item => item.TextContent));

        await Raise(host);
        Assert.Empty(host.FindAll(".lyra-alert"));
    }

    [Fact]
    public async Task A_title_given_by_the_host_replaces_the_counted_one()
    {
        var host = RenderHost(title: "Please correct the following");

        await Raise(host, NameRequired);

        Assert.Equal("Please correct the following", TitleOf(host));
    }

    [Fact]
    public void Outside_a_form_the_summary_refuses_to_render()
    {
        var exception = Assert.ThrowsAny<Exception>(() => Render<LyraValidationSummary>());

        Assert.Contains("EditContext", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void AHiddenSlotNeverDraws_EvenWhenItMatchesTheRequestedPositionAndThereAreErrors()
    {
        _store.Add(_context.Field(nameof(Model.Name)), "Erreur présente");
        var host = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(component => component.Value, _context)
            .AddChildContent<LyraValidationSummary>(summary => summary
                .Add(component => component.Position, LyraValidationSummaryPosition.Hidden)
                .Add(component => component.Slot, LyraValidationSummaryPosition.Hidden)));

        Assert.Single(host.FindComponents<LyraValidationSummary>());
        Assert.Empty(host.FindAll(".lyra-alert"));
    }

    [Fact]
    public async Task ChangingParametersWithTheSameEditContextKeepsValidationUpdatesWorking()
    {
        var host = RenderHost(title: "Avant");
        await Raise(host, (nameof(Model.Name), "Premier message"));

        host.Render(parameters => parameters.Add(component => component.Title, "Après"));
        Assert.Equal("Après", TitleOf(host));
        await Raise(host, (nameof(Model.Email), "Message remplacé"));

        Assert.Equal("Après", TitleOf(host));
        Assert.Equal(["Message remplacé"], host.FindAll(".lyra-validation-summary li").Select(item => item.TextContent));
        await Raise(host);
        Assert.Empty(host.FindAll(".lyra-validation-summary"));
    }
}
