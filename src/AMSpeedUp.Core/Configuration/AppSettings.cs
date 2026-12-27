using System.Text.Json;

namespace AMSpeedUp.Core.Configuration;

/// <summary>
/// Values that can change without touching code. Edit
/// src/AMSpeedUp.Core/Configuration/appsettings.json and rebuild.
/// An empty or invalid address means "not set up yet" and the matching button is hidden.
/// </summary>
public sealed record AppSettings
{
    private const string ResourceName = "AMSpeedUp.Core.appsettings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Where the "Get Pro" button sends people. Must be https.</summary>
    public string? CheckoutUrl { get; init; }

    /// <summary>Where the "Donate" button sends people. Must be https.</summary>
    public string? DonateUrl { get; init; }

    /// <summary>Which Polar organisation, and optionally which product benefit, a licence key must belong to.</summary>
    public PolarSettings? Polar { get; init; }

    public bool HasCheckoutUrl => IsUsableUrl(CheckoutUrl);

    public bool HasDonateUrl => IsUsableUrl(DonateUrl);

    /// <summary>Loads the settings file built into the app.</summary>
    public static AppSettings LoadEmbedded()
    {
        using var stream = typeof(AppSettings).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded settings file '{ResourceName}' is missing.");
        return Load(stream);
    }

    public static AppSettings Load(Stream json)
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // A broken settings file must never stop the app opening. Fall back to "nothing set up".
            return new AppSettings();
        }
    }

    /// <summary>Only absolute https addresses are allowed, so a typo can't open something unexpected.</summary>
    public static bool IsUsableUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url)
        && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && !string.IsNullOrEmpty(uri.Host);
}

/// <summary>
/// A licence key only turns on Pro if Polar finds it in AM Software's organisation, and, when a
/// benefit id is set, if it was issued by that product's licence key benefit. These ids aren't secret:
/// Polar's own guide says to put them in the app.
/// </summary>
public sealed record PolarSettings
{
    /// <summary>From Polar's dashboard: Settings, then Identifiers.</summary>
    public string? OrganizationId { get; init; }

    /// <summary>Optional. The id of the License Keys benefit on the Pro product.</summary>
    public string? BenefitId { get; init; }

    /// <summary>Use Polar's test site (sandbox.polar.sh) instead of the real one. Never in a release.</summary>
    public bool Sandbox { get; init; }

    public Guid? OrganizationGuid => Guid.TryParse(OrganizationId?.Trim(), out var id) && id != Guid.Empty ? id : null;

    public Guid? BenefitGuid => Guid.TryParse(BenefitId?.Trim(), out var id) && id != Guid.Empty ? id : null;

    public bool IsConfigured => OrganizationGuid is not null;
}
