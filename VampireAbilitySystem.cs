using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Server.Objectives.Components;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Vampire;
using Content.Shared.Vampire.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Vampire;

/// <summary>Bite (blood drain + infection), thralls, snare, shield, sanguine burst and heartseeker.</summary>
public sealed partial class VampireAbilitySystem : EntitySystem
{
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private MovementModStatusSystem _movement = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private VampireInfectionSystem _infection = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";

    /// <summary>IPCs and Dionae have no blood to drink.</summary>
    private static readonly HashSet<string> ForbiddenBodies = new() { "MobIpc", "MobDiona" };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireComponent, VampireBiteActionEvent>(OnBite);
        SubscribeLocalEvent<VampireComponent, VampireBiteDoAfterEvent>(OnBiteDone);
        SubscribeLocalEvent<VampireComponent, VampireThrallActionEvent>(OnThrall);
        SubscribeLocalEvent<VampireComponent, VampireThrallDoAfterEvent>(OnThrallDone);
        SubscribeLocalEvent<VampireComponent, VampireBloodSnareActionEvent>(OnSnare);
        SubscribeLocalEvent<VampireComponent, VampireCrimsonGripActionEvent>(OnGrip);
        SubscribeLocalEvent<VampireComponent, VampireBloodShieldActionEvent>(OnShield);
        SubscribeLocalEvent<VampireComponent, VampireSanguineBurstActionEvent>(OnBurst);
        SubscribeLocalEvent<VampireComponent, VampireHeartseekerActionEvent>(OnHeartseeker);
        SubscribeLocalEvent<VampireBloodShieldComponent, DamageModifyEvent>(OnShieldDamage);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var expired = new List<EntityUid>();
        var query = EntityQueryEnumerator<VampireBloodShieldComponent>();
        while (query.MoveNext(out var uid, out var shield))
        {
            if (now >= shield.EndTime)
                expired.Add(uid);
        }

        foreach (var uid in expired)
            RemComp<VampireBloodShieldComponent>(uid);

        var snaredEnded = new List<EntityUid>();
        var snared = EntityQueryEnumerator<VampireSnaredComponent>();
        while (snared.MoveNext(out var suid, out var snare))
        {
            if (now >= snare.EndTime)
                snaredEnded.Add(suid);
        }

        foreach (var uid in snaredEnded)
            RemComp<VampireSnaredComponent>(uid);
    }

    // ---------- helpers ----------

    private void AddBlood(EntityUid uid, float amount)
    {
        if (TryComp<SatiationComponent>(uid, out var satiation))
            _satiation.ModifyValue((uid, satiation), BloodType, amount);
    }

    private bool IsValidVictim(EntityUid vampire, EntityUid target, bool needsBlood, out string? failKey)
    {
        failKey = null;

        if (target == vampire || !_mobState.IsAlive(target))
        {
            failKey = "vampire-target-invalid";
            return false;
        }

        if (HasComp<VampireComponent>(target) || HasComp<VampireServantComponent>(target))
        {
            failKey = "vampire-target-already";
            return false;
        }

        if (MetaData(target).EntityPrototype?.ID is { } id && ForbiddenBodies.Contains(id))
        {
            failKey = "vampire-target-no-blood";
            return false;
        }

        if (needsBlood && !HasComp<BloodstreamComponent>(target))
        {
            failKey = "vampire-target-no-blood";
            return false;
        }

        return true;
    }

    // ---------- bite ----------

    private void OnBite(Entity<VampireComponent> ent, ref VampireBiteActionEvent args)
    {
        if (args.Handled)
            return;

        var target = args.Target;
        if (!IsValidVictim(ent.Owner, target, true, out var fail))
        {
            if (fail != null)
                _popup.PopupEntity(Loc.GetString(fail), ent.Owner, ent.Owner, PopupType.SmallCaution);
            return;
        }

        args.Handled = true;

        var doAfter = new DoAfterArgs(EntityManager, ent.Owner, ent.Comp.BiteTime, new VampireBiteDoAfterEvent(), ent.Owner, target: target)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            CancelDuplicate = true,
            DuplicateCondition = DuplicateConditions.None,
        };
        _doAfter.TryStartDoAfter(doAfter);

        _popup.PopupEntity(Loc.GetString("vampire-bite-begin-self"), ent.Owner, ent.Owner, PopupType.MediumCaution);
        _popup.PopupEntity(Loc.GetString("vampire-bite-begin-victim"), target, target, PopupType.LargeCaution);
    }

    private void OnBiteDone(Entity<VampireComponent> ent, ref VampireBiteDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;

        if (!IsValidVictim(ent.Owner, target, true, out _))
            return;

        _bloodstream.TryModifyBloodLevel(target, -FixedPoint2.New(ent.Comp.BiteBloodLoss));

        var wound = new DamageSpecifier();
        wound.DamageDict["Piercing"] = FixedPoint2.New(3);
        _damageable.TryChangeDamage(target, wound, origin: ent.Owner);

        // Count the bite for the "bite X victims" objective (stored on the mind).
        if (_mind.TryGetMind(ent.Owner, out var mindId, out _))
            EnsureComp<VampireMindTrackerComponent>(mindId).Bites++;

        var pact = HasComp<VampireBloodPactComponent>(ent.Owner); // Blood Pact: double blood, always infects
        AddBlood(ent.Owner, ent.Comp.BiteBloodGain * (pact ? 2f : 1f));

        var infected = (pact || _random.Prob(ent.Comp.InfectionChance)) && _infection.TryInfect(target);
        if (infected)
            _popup.PopupEntity(Loc.GetString("vampire-bite-infected"), target, target, PopupType.LargeCaution);

        _popup.PopupEntity(Loc.GetString("vampire-bite-done-self"), ent.Owner, ent.Owner, PopupType.Medium);
    }

    // ---------- thrall ----------

    private void OnThrall(Entity<VampireComponent> ent, ref VampireThrallActionEvent args)
    {
        if (args.Handled)
            return;

        var target = args.Target;
        if (!IsValidVictim(ent.Owner, target, false, out var fail))
        {
            if (fail != null)
                _popup.PopupEntity(Loc.GetString(fail), ent.Owner, ent.Owner, PopupType.SmallCaution);
            return;
        }

        args.Handled = true;

        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, ent.Owner, ent.Comp.ThrallTime, new VampireThrallDoAfterEvent(), ent.Owner, target: target)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            CancelDuplicate = true,
            DuplicateCondition = DuplicateConditions.None,
        });

        _popup.PopupEntity(Loc.GetString("vampire-thrall-begin-self"), ent.Owner, ent.Owner, PopupType.MediumCaution);
        _popup.PopupEntity(Loc.GetString("vampire-thrall-begin-victim"), target, target, PopupType.LargeCaution);
    }

    private void OnThrallDone(Entity<VampireComponent> ent, ref VampireThrallDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;

        if (!IsValidVictim(ent.Owner, target, false, out _))
            return;

        var servant = EnsureComp<VampireServantComponent>(target);
        servant.Master = ent.Owner;

        _popup.PopupEntity(Loc.GetString("vampire-thrall-done-self"), ent.Owner, ent.Owner, PopupType.Medium);
        _popup.PopupEntity(Loc.GetString("vampire-thrall-done-victim"), target, target, PopupType.LargeCaution);
    }

    // ---------- snare / shield / burst / heartseeker ----------

    private void OnSnare(Entity<VampireComponent> ent, ref VampireBloodSnareActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        _movement.TryAddMovementSpeedModDuration(args.Target, "StatusEffectVampireSnare", ent.Comp.SnareDuration, 0.1f, 0.1f);
        EnsureComp<VampireSnaredComponent>(args.Target).EndTime = _timing.CurTime + ent.Comp.SnareDuration;
        _popup.PopupEntity(Loc.GetString("vampire-snare-victim"), args.Target, args.Target, PopupType.MediumCaution);
    }

    private void OnGrip(Entity<VampireComponent> ent, ref VampireCrimsonGripActionEvent args)
    {
        if (args.Handled)
            return;

        var target = args.Target;
        if (target == ent.Owner || !_mobState.IsAlive(target))
            return;

        args.Handled = true;

        // Yank the target to the vampire and daze them for a moment.
        _throwing.TryThrow(target, Transform(ent.Owner).Coordinates, 12f, ent.Owner, pushbackRatio: 0f, recoil: false, doSpin: false);
        _stun.TryAddParalyzeDuration(target, TimeSpan.FromSeconds(1));
        _popup.PopupEntity(Loc.GetString("vampire-grip-victim"), target, target, PopupType.MediumCaution);
    }

    private void OnShield(Entity<VampireComponent> ent, ref VampireBloodShieldActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var shield = EnsureComp<VampireBloodShieldComponent>(ent.Owner);
        shield.EndTime = _timing.CurTime + ent.Comp.ShieldDuration;
        _popup.PopupEntity(Loc.GetString("vampire-shield-up"), ent.Owner, ent.Owner, PopupType.Medium);
    }

    private void OnShieldDamage(Entity<VampireBloodShieldComponent> ent, DamageModifyEvent args)
    {
        if (args.Damage.GetTotal() <= FixedPoint2.Zero)
            return; // do not weaken healing

        args.Damage = args.Damage * ent.Comp.DamageMultiplier;
    }

    private void OnBurst(Entity<VampireComponent> ent, ref VampireSanguineBurstActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var coords = Transform(ent.Owner).Coordinates;

        foreach (var target in _lookup.GetEntitiesInRange<MobStateComponent>(coords, ent.Comp.BurstRange))
        {
            if (target.Owner == ent.Owner || HasComp<VampireComponent>(target.Owner) || !_mobState.IsAlive(target.Owner))
                continue;

            var damage = new DamageSpecifier();
            damage.DamageDict["Slash"] = FixedPoint2.New(ent.Comp.BurstDamage);
            _damageable.TryChangeDamage(target.Owner, damage, origin: ent.Owner);
            _stun.TryAddParalyzeDuration(target.Owner, TimeSpan.FromSeconds(1.5));
        }

        _popup.PopupEntity(Loc.GetString("vampire-burst"), ent.Owner, PopupType.LargeCaution);
    }

    private void OnHeartseeker(Entity<VampireComponent> ent, ref VampireHeartseekerActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        var origin = _transform.GetWorldPosition(ent.Owner);
        var count = 0;
        var nearest = float.MaxValue;

        foreach (var target in _lookup.GetEntitiesInRange<BloodstreamComponent>(Transform(ent.Owner).Coordinates, ent.Comp.HeartseekerRange))
        {
            if (target.Owner == ent.Owner || !_mobState.IsAlive(target.Owner))
                continue;

            count++;
            nearest = MathF.Min(nearest, (_transform.GetWorldPosition(target.Owner) - origin).Length());
        }

        var message = count == 0
            ? Loc.GetString("vampire-heartseeker-none")
            : Loc.GetString("vampire-heartseeker-found", ("count", count), ("distance", (int) MathF.Round(nearest)));
        _popup.PopupEntity(message, ent.Owner, ent.Owner, PopupType.Medium);
    }
}
