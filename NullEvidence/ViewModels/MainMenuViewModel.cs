using System.ComponentModel.DataAnnotations;
using NullEvidence.Models.Game;

namespace NullEvidence.ViewModels;

public sealed record MainMenuViewModel(string? ActiveCaseId, string? ActiveCaseDisplayNumber, SettingsViewModel Settings);

public sealed class SettingsViewModel
{
    [Required, StringLength(32)]
    public string DisplayName { get; set; } = "Detective";
    [EnumDataType(typeof(AccentColor))]
    public AccentColor Accent { get; set; }
    public bool AmbientRain { get; set; }
    public bool SoundEffects { get; set; }
    [Range(0, 100)]
    public int Volume { get; set; } = 35;
    public bool HideLineNumbers { get; set; }
    public bool DisableWrap { get; set; }
    public bool ReducedMotion { get; set; }

    [Range(12, 24, ErrorMessage = "Choose a size between 12 and 24 pixels.")]
    public int EditorFontSize { get; set; } = 15;
}
