namespace Content.Shared.Vampire.Components;

/// <summary>Keen Senses: for a while you see the health of every living thing. The HUD comes from the prototype.</summary>
[RegisterComponent]
public sealed partial class VampireKeenSensesComponent : Component
{
    [DataField] public TimeSpan Duration = TimeSpan.FromSeconds(30);
    public TimeSpan EndTime;
}

/// <summary>Mist Form: almost nothing can hurt you for a few seconds, and you move faster.</summary>
[RegisterComponent]
public sealed partial class VampireMistFormComponent : Component
{
    [DataField] public TimeSpan Duration = TimeSpan.FromSeconds(8);
    [DataField] public float DamageMultiplier = 0.1f;
    [DataField] public float SpeedModifier = 1.5f;
    public TimeSpan EndTime;
}

/// <summary>Blood Pact: for a while every bite gives double blood and always infects.</summary>
[RegisterComponent]
public sealed partial class VampireBloodPactComponent : Component
{
    [DataField] public TimeSpan Duration = TimeSpan.FromSeconds(90);
    public TimeSpan EndTime;
}

/// <summary>Last Gasp (passive): falling into critical condition instantly heals you, once per cooldown.</summary>
[RegisterComponent]
public sealed partial class VampireLastGaspComponent : Component
{
    [DataField] public TimeSpan Cooldown = TimeSpan.FromMinutes(10);
    [DataField] public float HealAmount = 200f;

    /// <summary>The blood left after using it.</summary>
    [DataField] public float BloodLeft = 10f;

    public TimeSpan NextUse;
}
