using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Movement.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Popups;
using Content.Shared.Vampire;
using Content.Shared.Vampire.Components;
using Content.Shared.Weapons.Melee.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Vampire;

/// <summary>
/// Metamorphosis. Phase 1 (30 s): heavy resistances, speed, regeneration and claws.
/// Phase 2 (permanent): the vampire is stuck between forms. Weaker buffs, but weak to fire and cold
/// and loses blood faster. Only an admin command restores the normal form.
/// </summary>
public sealed partial class VampireMetamorphosisSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MovementModStatusSystem _movement = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly EntProtoId FullComponents = "VampireFullFormComponents";
    private static readonly EntProtoId HalfComponents = "VampireHalfFormComponents";
    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireComponent, VampireMetamorphosisActionEvent>(OnAction);
        SubscribeLocalEvent<VampireFullFormComponent, ComponentStartup>(OnFullStartup);
        SubscribeLocalEvent<VampireFullFormComponent, DamageModifyEvent>(OnFullDamage);
        SubscribeLocalEvent<VampireHalfFormComponent, DamageModifyEvent>(OnHalfDamage);
        SubscribeLocalEvent<VampireFullFormComponent, ExaminedEvent>(OnFullExamined);
        SubscribeLocalEvent<VampireHalfFormComponent, ExaminedEvent>(OnHalfExamined);
    }

    private void OnAction(Entity<VampireComponent> ent, ref VampireMetamorphosisActionEvent args)
    {
        if (args.Handled || HasComp<VampireFullFormComponent>(ent.Owner))
            return; // already transformed: not performed, so the blood is not spent

        args.Handled = true;

        RemComp<VampireHalfFormComponent>(ent.Owner);
        RemComp<BonusMeleeDamageComponent>(ent.Owner);
        EntityManager.AddComponents(ent.Owner, _proto.Index(FullComponents), removeExisting: false);

        _popup.PopupEntity(Loc.GetString("vampire-form-full-start"), ent.Owner, ent.Owner, PopupType.LargeCaution);
    }

    private void OnFullStartup(Entity<VampireFullFormComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.EndTime = _timing.CurTime + ent.Comp.Duration;
        ent.Comp.NextTick = _timing.CurTime;
    }

    private void OnFullDamage(Entity<VampireFullFormComponent> ent, DamageModifyEvent args)
    {
        ApplyMultipliers(args, ent.Comp.Multipliers);
    }

    private void OnHalfDamage(Entity<VampireHalfFormComponent> ent, DamageModifyEvent args)
    {
        ApplyMultipliers(args, ent.Comp.Multipliers);
    }

    private static void ApplyMultipliers(DamageModifyEvent args, Dictionary<string, float> multipliers)
    {
        foreach (var (type, multiplier) in multipliers)
        {
            // Only scale damage that is actually being dealt, never healing.
            if (args.Damage.DamageDict.TryGetValue(type, out var value) && value > FixedPoint2.Zero)
                args.Damage.DamageDict[type] = FixedPoint2.New(value.Float() * multiplier);
        }
    }

    private void OnFullExamined(Entity<VampireFullFormComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("vampire-form-full-examine"));
    }

    private void OnHalfExamined(Entity<VampireHalfFormComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("vampire-form-half-examine"));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var ended = new List<EntityUid>();

        var full = EntityQueryEnumerator<VampireFullFormComponent>();
        while (full.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextTick)
                continue;
            comp.NextTick = now + TickInterval;

            if (now >= comp.EndTime)
            {
                ended.Add(uid);
                continue;
            }

            _movement.TryAddMovementSpeedModDuration(uid, "StatusEffectVampireFullForm",
                TimeSpan.FromSeconds(3), comp.SpeedModifier, comp.SpeedModifier);

            var heal = VampireDamage.Heal(comp.HealBrute, comp.HealBurn);
            _damageable.TryChangeDamage(uid, heal, ignoreResistances: true, origin: uid);
        }

        foreach (var uid in ended)
            EndFullForm(uid);

        var half = EntityQueryEnumerator<VampireHalfFormComponent>();
        while (half.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextTick)
                continue;
            comp.NextTick = now + TickInterval;

            _movement.TryAddMovementSpeedModDuration(uid, "StatusEffectVampireHalfForm",
                TimeSpan.FromSeconds(3), comp.SpeedModifier, comp.SpeedModifier);

            if (TryComp<SatiationComponent>(uid, out var satiation))
                _satiation.ModifyValue((uid, satiation), BloodType, -comp.ExtraBloodDrain);
        }
    }

    /// <summary>The burst is over. The vampire does NOT become human again: they get stuck in the half form.</summary>
    private void EndFullForm(EntityUid uid)
    {
        RemComp<VampireFullFormComponent>(uid);
        RemComp<BonusMeleeDamageComponent>(uid);
        EntityManager.AddComponents(uid, _proto.Index(HalfComponents), removeExisting: false);

        _popup.PopupEntity(Loc.GetString("vampire-form-half-start"), uid, uid, PopupType.LargeCaution);
    }

    /// <summary>Removes both forms and gives the normal body back (admin command).</summary>
    public void Restore(EntityUid uid)
    {
        RemComp<VampireFullFormComponent>(uid);
        RemComp<VampireHalfFormComponent>(uid);
        RemComp<BonusMeleeDamageComponent>(uid);
        _popup.PopupEntity(Loc.GetString("vampire-form-restored"), uid, uid, PopupType.Medium);
    }
}
