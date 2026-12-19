using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Movement.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Overlays;
using Content.Shared.Popups;
using Content.Shared.Vampire;
using Content.Shared.Vampire.Components;
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Vampire;

/// <summary>Keen Senses, Mist Form, Blood Pact and Last Gasp.</summary>
public sealed partial class VampireSupportSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MovementModStatusSystem _movement = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly EntProtoId KeenComponents = "VampireKeenSensesComponents";
    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(0.5);

    private TimeSpan _nextTick;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireComponent, VampireKeenSensesActionEvent>(OnKeenSenses);
        SubscribeLocalEvent<VampireComponent, VampireMistFormActionEvent>(OnMistForm);
        SubscribeLocalEvent<VampireComponent, VampireBloodPactActionEvent>(OnBloodPact);
        SubscribeLocalEvent<VampireComponent, VampireBloodEchoActionEvent>(OnBloodEcho);
        SubscribeLocalEvent<VampireMistFormComponent, DamageModifyEvent>(OnMistDamage);
        SubscribeLocalEvent<VampireLastGaspComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    private void OnKeenSenses(Entity<VampireComponent> ent, ref VampireKeenSensesActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        if (!HasComp<VampireKeenSensesComponent>(ent.Owner))
            EntityManager.AddComponents(ent.Owner, _proto.Index(KeenComponents), removeExisting: false);

        if (TryComp<VampireKeenSensesComponent>(ent.Owner, out var keen))
            keen.EndTime = _timing.CurTime + keen.Duration;

        _popup.PopupEntity(Loc.GetString("vampire-keen-senses"), ent.Owner, ent.Owner, PopupType.Medium);
    }

    private void OnMistForm(Entity<VampireComponent> ent, ref VampireMistFormActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var mist = EnsureComp<VampireMistFormComponent>(ent.Owner);
        mist.EndTime = _timing.CurTime + mist.Duration;
        _popup.PopupEntity(Loc.GetString("vampire-mist-start"), ent.Owner, ent.Owner, PopupType.MediumCaution);
    }

    private void OnBloodPact(Entity<VampireComponent> ent, ref VampireBloodPactActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var pact = EnsureComp<VampireBloodPactComponent>(ent.Owner);
        pact.EndTime = _timing.CurTime + pact.Duration;
        _popup.PopupEntity(Loc.GetString("vampire-pact-start"), ent.Owner, ent.Owner, PopupType.MediumCaution);
    }

    /// <summary>Blood Echo: leaves two red afterimages around you for a few seconds. They draw the eye away from you.</summary>
    private void OnBloodEcho(Entity<VampireComponent> ent, ref VampireBloodEchoActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        var coords = Transform(ent.Owner).Coordinates;
        foreach (var offset in new[] { new Vector2(1f, 0.4f), new Vector2(-1f, -0.4f) })
            Spawn("VampireEchoDecoy", coords.Offset(offset));

        _popup.PopupEntity(Loc.GetString("vampire-echo"), ent.Owner, ent.Owner, PopupType.Medium);
    }

    private void OnMistDamage(Entity<VampireMistFormComponent> ent, DamageModifyEvent args)
    {
        if (args.Damage.GetTotal() <= FixedPoint2.Zero)
            return; // never weaken healing

        args.Damage = args.Damage * ent.Comp.DamageMultiplier;
    }

    private void OnMobStateChanged(Entity<VampireLastGaspComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Critical || _timing.CurTime < ent.Comp.NextUse)
            return;

        ent.Comp.NextUse = _timing.CurTime + ent.Comp.Cooldown;

        var amount = ent.Comp.HealAmount;
        _damageable.TryChangeDamage(ent.Owner, VampireDamage.Heal(amount, amount, amount, amount),
            ignoreResistances: true, origin: ent.Owner);

        // The price: almost all of your blood.
        if (TryComp<SatiationComponent>(ent.Owner, out var satiation) &&
            _satiation.GetValueOrNull((ent.Owner, satiation), BloodType) is { } blood &&
            blood > ent.Comp.BloodLeft)
        {
            _satiation.SetValue((ent.Owner, satiation), BloodType, ent.Comp.BloodLeft);
        }

        _popup.PopupEntity(Loc.GetString("vampire-last-gasp"), ent.Owner, ent.Owner, PopupType.LargeCaution);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextTick)
            return;
        _nextTick = now + TickInterval;

        var endedKeen = new List<EntityUid>();
        var keen = EntityQueryEnumerator<VampireKeenSensesComponent>();
        while (keen.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.EndTime)
                endedKeen.Add(uid);
        }

        foreach (var uid in endedKeen)
        {
            RemComp<VampireKeenSensesComponent>(uid);
            RemComp<ShowHealthBarsComponent>(uid);
            RemComp<ShowHealthIconsComponent>(uid);
        }

        var endedMist = new List<EntityUid>();
        var mist = EntityQueryEnumerator<VampireMistFormComponent>();
        while (mist.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.EndTime)
            {
                endedMist.Add(uid);
                continue;
            }

            _movement.TryAddMovementSpeedModDuration(uid, "StatusEffectVampireMist",
                TimeSpan.FromSeconds(2), comp.SpeedModifier, comp.SpeedModifier);
        }

        foreach (var uid in endedMist)
            RemComp<VampireMistFormComponent>(uid);

        var endedPact = new List<EntityUid>();
        var pact = EntityQueryEnumerator<VampireBloodPactComponent>();
        while (pact.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.EndTime)
                endedPact.Add(uid);
        }

        foreach (var uid in endedPact)
            RemComp<VampireBloodPactComponent>(uid);
    }
}
