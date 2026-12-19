namespace Content.Shared.Vampire.Components;

/// <summary>
/// Phase 1 of Metamorphosis: a short, brutal burst of power. When it ends the vampire does NOT
/// turn back into a human: they stay in the half form (<see cref="VampireHalfFormComponent"/>).
/// Claws come from a BonusMeleeDamage component in the VampireFullFormComponents prototype.
/// </summary>
[RegisterComponent]
public sealed partial class VampireFullFormComponent : Component
{
    [DataField] public TimeSpan Duration = TimeSpan.FromSeconds(30);
    public TimeSpan EndTime;
    public TimeSpan NextTick;

    /// <summary>Incoming damage multipliers by damage type (below 1 = resistance).</summary>
    [DataField]
    public Dictionary<string, float> Multipliers = new()
    {
        ["Blunt"] = 0.5f, ["Slash"] = 0.5f, ["Piercing"] = 0.5f, ["Heat"] = 0.8f, ["Cold"] = 0.7f, ["Shock"] = 0.8f,
    };

    [DataField] public float SpeedModifier = 1.3f;
    [DataField] public float HealBrute = 3f;
    [DataField] public float HealBurn = 2f;
}

/// <summary>
/// Phase 2: the vampire is stuck between forms, half human and half mutant. Permanent until an admin
/// restores them. Weaker buffs, and a severe weakness to fire and cold, plus faster blood loss.
/// </summary>
[RegisterComponent]
public sealed partial class VampireHalfFormComponent : Component
{
    public TimeSpan NextTick;

    [DataField]
    public Dictionary<string, float> Multipliers = new()
    {
        ["Blunt"] = 0.85f, ["Slash"] = 0.85f, ["Piercing"] = 0.85f, // chitin plates
        ["Heat"] = 1.6f, ["Cold"] = 1.3f,                           // the weakness
    };

    [DataField] public float SpeedModifier = 1.1f;

    /// <summary>Extra blood lost per second on top of the normal drain.</summary>
    [DataField] public float ExtraBloodDrain = 0.03f;
}
