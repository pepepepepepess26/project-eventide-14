using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared.Vampire.Components;

/// <summary>
/// Makes the client draw a vampire overlay (red eyes, fangs, chitin, wings) over the body.
/// Added at runtime by the server; the visual state travels through appearance data.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class VampireVisualsComponent : Component
{
    [DataField]
    public string Rsi = "/Textures/_Eventide/Mobs/Vampire/vampire_overlays.rsi";

    [DataField]
    public string EffectRsi = "/Textures/_Eventide/Effects/vampire.rsi";
}

[Serializable, NetSerializable]
public enum VampireVisuals : byte
{
    State,
    Effect,
}

/// <summary>Which overlay to show. Higher forms win over lower ones.</summary>
[Serializable, NetSerializable]
public enum VampireVisualState : byte
{
    None,
    Servant,
    Vampire,
    Half,
    Full,
}

/// <summary>A short-lived effect drawn above the body.</summary>
[Serializable, NetSerializable]
public enum VampireEffectState : byte
{
    None,
    Snare,
    Shield,
    Mist,
}

[Serializable, NetSerializable]
public enum VampireVisualLayers : byte
{
    Overlay,
    Effect,
}
