using Content.Shared.Vampire.Components;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.Server.Vampire;

/// <summary>
/// Chooses which overlay a vampire, a servant or a transformed vampire should show.
/// Changes are collected and applied on the next update, so removing a component never races with the check.
/// </summary>
public sealed partial class VampireVisualsSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    private readonly HashSet<EntityUid> _dirty = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<VampireComponent, ComponentStartup>(OnVampireChanged);
        SubscribeLocalEvent<VampireComponent, ComponentShutdown>(OnVampireShutdown);
        SubscribeLocalEvent<VampireServantComponent, ComponentStartup>(OnServantChanged);
        SubscribeLocalEvent<VampireServantComponent, ComponentShutdown>(OnServantShutdown);
        SubscribeLocalEvent<VampireFullFormComponent, ComponentStartup>(OnFullChanged);
        SubscribeLocalEvent<VampireFullFormComponent, ComponentShutdown>(OnFullShutdown);
        SubscribeLocalEvent<VampireHalfFormComponent, ComponentStartup>(OnHalfChanged);
        SubscribeLocalEvent<VampireHalfFormComponent, ComponentShutdown>(OnHalfShutdown);
        SubscribeLocalEvent<VampireBloodShieldComponent, ComponentStartup>(OnShieldChanged);
        SubscribeLocalEvent<VampireBloodShieldComponent, ComponentShutdown>(OnShieldShutdown);
        SubscribeLocalEvent<VampireMistFormComponent, ComponentStartup>(OnMistChanged);
        SubscribeLocalEvent<VampireMistFormComponent, ComponentShutdown>(OnMistShutdown);
        SubscribeLocalEvent<VampireSnaredComponent, ComponentStartup>(OnSnaredChanged);
        SubscribeLocalEvent<VampireSnaredComponent, ComponentShutdown>(OnSnaredShutdown);
    }

    private void OnVampireChanged(Entity<VampireComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnVampireShutdown(Entity<VampireComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);
    private void OnServantChanged(Entity<VampireServantComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnServantShutdown(Entity<VampireServantComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);
    private void OnFullChanged(Entity<VampireFullFormComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnFullShutdown(Entity<VampireFullFormComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);
    private void OnHalfChanged(Entity<VampireHalfFormComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnHalfShutdown(Entity<VampireHalfFormComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);

    private void OnShieldChanged(Entity<VampireBloodShieldComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnShieldShutdown(Entity<VampireBloodShieldComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);
    private void OnMistChanged(Entity<VampireMistFormComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnMistShutdown(Entity<VampireMistFormComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);
    private void OnSnaredChanged(Entity<VampireSnaredComponent> ent, ref ComponentStartup args) => _dirty.Add(ent.Owner);
    private void OnSnaredShutdown(Entity<VampireSnaredComponent> ent, ref ComponentShutdown args) => _dirty.Add(ent.Owner);

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_dirty.Count == 0)
            return;

        var pending = new List<EntityUid>(_dirty);
        _dirty.Clear();

        foreach (var uid in pending)
        {
            if (!Exists(uid) || TerminatingOrDeleted(uid))
                continue;

            var state = GetState(uid);
            var effect = GetEffect(uid);
            if (state != VampireVisualState.None || effect != VampireEffectState.None)
                EnsureComp<VampireVisualsComponent>(uid);

            if (TryComp<AppearanceComponent>(uid, out var appearance))
            {
                _appearance.SetData(uid, VampireVisuals.State, state, appearance);
                _appearance.SetData(uid, VampireVisuals.Effect, effect, appearance);
            }
        }
    }

    private VampireVisualState GetState(EntityUid uid)
    {
        if (HasComp<VampireFullFormComponent>(uid))
            return VampireVisualState.Full;
        if (HasComp<VampireHalfFormComponent>(uid))
            return VampireVisualState.Half;
        if (HasComp<VampireComponent>(uid))
            return VampireVisualState.Vampire;
        if (HasComp<VampireServantComponent>(uid))
            return VampireVisualState.Servant;
        return VampireVisualState.None;
    }

    private VampireEffectState GetEffect(EntityUid uid)
    {
        if (HasComp<VampireMistFormComponent>(uid))
            return VampireEffectState.Mist;
        if (HasComp<VampireBloodShieldComponent>(uid))
            return VampireEffectState.Shield;
        if (HasComp<VampireSnaredComponent>(uid))
            return VampireEffectState.Snare;
        return VampireEffectState.None;
    }
}
