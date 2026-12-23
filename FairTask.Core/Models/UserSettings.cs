namespace FairTask.Core.Models;

/// <summary>
/// Rakenduse seadistused, mis salvestatakse andmebaasi ühe reana:
/// Gemini API võti ja teemavalik rakenduse käivitumise hetkeks.
/// </summary>
public class UserSettings
{
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Google Gemini API võti. Tühi tähendab, et võtit ei ole sisestatud.</summary>
    public string GeminiApiKey { get; set; } = string.Empty;

    /// <summary>Kas rakendus käivitub tumedas teemas.</summary>
    public bool DefaultDarkTheme { get; set; }
}