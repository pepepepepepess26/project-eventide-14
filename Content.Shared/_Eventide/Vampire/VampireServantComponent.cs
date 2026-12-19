namespace Content.Shared.Vampire.Components;

/// <summary>A servant obeys only the vampire who created it. Servants cannot be taken by another vampire.</summary>
[RegisterComponent]
public sealed partial class VampireServantComponent : Component
{
    [DataField]
    public EntityUid? Master;
}
