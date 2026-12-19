namespace Content.Shared.Vampire.Components;

/// <summary>Temporary damage reduction from the Blood Shield ability.</summary>
[RegisterComponent]
public sealed partial class VampireBloodShieldComponent : Component
{
    [DataField]
    public TimeSpan EndTime;

    /// <summary>Incoming damage is multiplied by this (0.5 = half).</summary>
    [DataField]
    public float DamageMultiplier = 0.5f;
}
