namespace NullEvidence.Models.Game;

public sealed class Player
{
    public int Id { get; set; }
    public required string DisplayName { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public PlayerSettings Settings { get; set; } = new();
}

public enum AccentColor { Cyan, Emerald, Amber, Violet }

public sealed class PlayerSettings
{
    public int PlayerId { get; set; }
    public AccentColor Accent { get; set; }
    public bool AmbientRain { get; set; }
    public bool SoundEffects { get; set; }
    public int Volume { get; set; } = 35;
    public bool HideLineNumbers { get; set; }
    public bool DisableWrap { get; set; }
    public bool ReducedMotion { get; set; }
    public int EditorFontSize { get; set; } = 15;
}
