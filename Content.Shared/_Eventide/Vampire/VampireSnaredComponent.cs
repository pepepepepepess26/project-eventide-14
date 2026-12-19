namespace Content.Shared.Vampire.Components;

/// <summary>Marks a victim of Blood Snare for a few seconds (the slowdown itself is a movement status effect).</summary>
[RegisterComponent]
public sealed partial class VampireSnaredComponent : Component
{
    public TimeSpan EndTime;
}
