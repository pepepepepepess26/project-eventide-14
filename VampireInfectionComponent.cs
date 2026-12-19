namespace Content.Shared.Vampire.Components;

/// <summary>
/// Five-stage infection. Add it with the admin command: addcomp &lt;uid&gt; VampireInfection.
/// </summary>
[RegisterComponent]
public sealed partial class VampireInfectionComponent : Component
{
    [DataField]
    public int Stage = 1;

    [DataField]
    public TimeSpan StageDuration = TimeSpan.FromSeconds(90);

    [DataField]
    public TimeSpan NextStageTime;

    [DataField]
    public TimeSpan NextSlowRefresh;

    [DataField]
    public TimeSpan NextBleed;

    [DataField]
    public TimeSpan NextDrowsy;

    /// <summary>Since when the carrier has continuously stood in low pressure (stage IV cure).</summary>
    [DataField]
    public TimeSpan? LowPressureSince;

    [DataField]
    public TimeSpan LowPressureCureTime = TimeSpan.FromSeconds(25);

    /// <summary>Stages I-III are cured when both reagents are in the blood at once.</summary>
    [DataField]
    public float CureReagentAmount = 1f;
}

/// <summary>Short immunity after a successful cure.</summary>
[RegisterComponent]
public sealed partial class VampireInfectionImmunityComponent : Component
{
    [DataField]
    public TimeSpan EndTime;

    [DataField]
    public TimeSpan Duration = TimeSpan.FromMinutes(5);
}
