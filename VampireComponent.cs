using Robust.Shared.GameStates;

namespace Content.Shared.Vampire.Components;

/// <summary>
/// Marks a fully transformed vampire. Blood itself lives in the BloodVampire satiation;
/// this component keeps the shop balance in sync and holds ability numbers.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class VampireComponent : Component
{
    /// <summary>Last shop balance we saw. Used to detect purchases. -1 = not synced yet.</summary>
    [DataField]
    public int LastBalance = -1;

    /// <summary>Next time we may deal damage for an empty blood pool.</summary>
    public TimeSpan NextStarve;

    // --- Bite ---
    [DataField] public TimeSpan BiteTime = TimeSpan.FromSeconds(3);
    /// <summary>Blood volume taken from the victim (units of their bloodstream).</summary>
    [DataField] public float BiteBloodLoss = 40f;
    /// <summary>Blood the vampire gains (0-100 scale).</summary>
    [DataField] public float BiteBloodGain = 15f;
    /// <summary>Chance that a bite infects the victim.</summary>
    [DataField] public float InfectionChance = 0.3f;

    // --- Abilities ---
    [DataField] public TimeSpan DashDuration = TimeSpan.FromSeconds(5);
    [DataField] public float DashSpeedModifier = 1.5f;
    [DataField] public float RegenBrute = 15f;
    [DataField] public float RegenBurn = 10f;
    [DataField] public float RegenToxin = 10f;
    [DataField] public TimeSpan SnareDuration = TimeSpan.FromSeconds(4);
    [DataField] public TimeSpan ShieldDuration = TimeSpan.FromSeconds(10);
    [DataField] public float BurstRange = 3f;
    [DataField] public float BurstDamage = 12f;
    [DataField] public float HeartseekerRange = 14f;
    [DataField] public TimeSpan ThrallTime = TimeSpan.FromSeconds(5);
}
