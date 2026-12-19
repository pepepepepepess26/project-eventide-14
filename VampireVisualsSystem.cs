using Content.Shared.Vampire.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Utility;

namespace Content.Client.Vampire;

/// <summary>Draws the vampire overlay (eyes, fangs, chitin, wings) and short effects (shield, mist, snare).</summary>
public sealed partial class VampireVisualsSystem : VisualizerSystem<VampireVisualsComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, VampireVisualsComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        var ent = (uid, args.Sprite);

        // Body overlay.
        if (!args.TryGetData<VampireVisualState>(VampireVisuals.State, out var state))
            state = VampireVisualState.None;

        if (!SpriteSystem.LayerMapTryGet(ent, VampireVisualLayers.Overlay, out var overlay, false))
            overlay = SpriteSystem.LayerMapReserve(ent, VampireVisualLayers.Overlay);

        if (state == VampireVisualState.None)
        {
            SpriteSystem.LayerSetVisible(ent, overlay, false);
        }
        else
        {
            var name = state switch
            {
                VampireVisualState.Servant => "servant",
                VampireVisualState.Vampire => "vampire",
                VampireVisualState.Half => "half",
                _ => "full",
            };

            SpriteSystem.LayerSetRsi(ent, overlay, new ResPath(component.Rsi), name);
            SpriteSystem.LayerSetVisible(ent, overlay, true);
        }

        // Short-lived effect, drawn above the overlay.
        if (!args.TryGetData<VampireEffectState>(VampireVisuals.Effect, out var effect))
            effect = VampireEffectState.None;

        if (!SpriteSystem.LayerMapTryGet(ent, VampireVisualLayers.Effect, out var effectLayer, false))
            effectLayer = SpriteSystem.LayerMapReserve(ent, VampireVisualLayers.Effect);

        if (effect == VampireEffectState.None)
        {
            SpriteSystem.LayerSetVisible(ent, effectLayer, false);
            return;
        }

        var effectName = effect switch
        {
            VampireEffectState.Snare => "blood_snare",
            VampireEffectState.Shield => "blood_shield",
            _ => "mist",
        };

        SpriteSystem.LayerSetRsi(ent, effectLayer, new ResPath(component.EffectRsi), effectName);
        SpriteSystem.LayerSetVisible(ent, effectLayer, true);
    }
}
