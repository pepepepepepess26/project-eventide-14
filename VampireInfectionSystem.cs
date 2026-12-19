using Content.Server.Atmos.EntitySystems;
using Content.Shared.Alert;
using Content.Shared.Atmos;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Nutrition;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Vampire.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Vampire;

/// <summary>
/// Five-stage vampire infection: I slowdown, II bleeding, III drowsiness, IV cannot eat/drink,
/// V full transformation. Each stage lasts StageDuration (90s by default).
/// </summary>
public sealed partial class VampireInfectionSystem : EntitySystem
{
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementModStatusSystem _movement = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly ProtoId<AlertPrototype> InfectionAlert = "VampireInfection";
    private static readonly ProtoId<AlertPrototype> ImmunityAlert = "VampireInfectionImmunity";
    private static readonly EntProtoId TransformComponents = "VampireTransformComponents";
    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";

    /// <summary>A new vampire starts with at least this much blood.</summary>
    private const float StartingBlood = 30f;

    private TimeSpan _nextTick;
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(0.5);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireInfectionComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<VampireInfectionComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<VampireInfectionComponent, IngestionAttemptEvent>(OnIngestAttempt);
        SubscribeLocalEvent<VampireInfectionImmunityComponent, ComponentStartup>(OnImmunityStartup);
        SubscribeLocalEvent<VampireInfectionImmunityComponent, ComponentShutdown>(OnImmunityShutdown);
    }

    private void OnStartup(Entity<VampireInfectionComponent> ent, ref ComponentStartup args)
    {
        var now = _timing.CurTime;
        ent.Comp.NextStageTime = now + ent.Comp.StageDuration;
        ent.Comp.NextBleed = now + TimeSpan.FromSeconds(20);
        ent.Comp.NextDrowsy = now;
        _alerts.ShowAlert(ent.Owner, InfectionAlert, (short) ent.Comp.Stage);
    }

    private void OnShutdown(Entity<VampireInfectionComponent> ent, ref ComponentShutdown args)
    {
        _alerts.ClearAlert(ent.Owner, InfectionAlert);
    }

    private void OnImmunityStartup(Entity<VampireInfectionImmunityComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.EndTime = _timing.CurTime + ent.Comp.Duration;
        _alerts.ShowAlert(ent.Owner, ImmunityAlert);
    }

    private void OnImmunityShutdown(Entity<VampireInfectionImmunityComponent> ent, ref ComponentShutdown args)
    {
        _alerts.ClearAlert(ent.Owner, ImmunityAlert);
    }

    private void OnIngestAttempt(Entity<VampireInfectionComponent> ent, ref IngestionAttemptEvent args)
    {
        if (ent.Comp.Stage < 4)
            return;

        args.Cancelled = true;
        _popup.PopupEntity(Loc.GetString("vampire-infection-cannot-eat"), ent.Owner, ent.Owner);
    }

    /// <summary>Starts the infection. Returns false if the target is immune or already infected.</summary>
    public bool TryInfect(EntityUid target)
    {
        if (HasComp<VampireInfectionComponent>(target) ||
            HasComp<VampireInfectionImmunityComponent>(target) ||
            HasComp<VampireComponent>(target))
        {
            return false;
        }

        EnsureComp<VampireInfectionComponent>(target);
        return true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;

        // Immunity timers.
        var immunity = EntityQueryEnumerator<VampireInfectionImmunityComponent>();
        var expired = new List<EntityUid>();
        while (immunity.MoveNext(out var iuid, out var imm))
        {
            if (now >= imm.EndTime)
                expired.Add(iuid);
        }
        foreach (var uid in expired)
            RemComp<VampireInfectionImmunityComponent>(uid);

        if (now < _nextTick)
            return;
        _nextTick = now + TickInterval;

        var toCure = new List<EntityUid>();
        var toConvert = new List<EntityUid>();

        var query = EntityQueryEnumerator<VampireInfectionComponent>();
        while (query.MoveNext(out var uid, out var infection))
        {
            // The disease does not progress in a dead body.
            if (_mobState.IsDead(uid))
            {
                infection.NextStageTime += TickInterval;
                continue;
            }

            if (ShouldCure((uid, infection), now))
            {
                toCure.Add(uid);
                continue;
            }

            ApplyStageEffects((uid, infection), now);

            if (now >= infection.NextStageTime)
            {
                infection.Stage++;
                if (infection.Stage > 5)
                {
                    toConvert.Add(uid);
                    continue;
                }

                infection.NextStageTime = now + infection.StageDuration;
                _alerts.ShowAlert(uid, InfectionAlert, (short) infection.Stage);
                _popup.PopupEntity(Loc.GetString($"vampire-infection-stage-{infection.Stage}"), uid, uid, PopupType.MediumCaution);
            }
        }

        foreach (var uid in toCure)
            Cure(uid);
        foreach (var uid in toConvert)
            MakeVampire(uid);
    }

    private bool ShouldCure(Entity<VampireInfectionComponent> ent, TimeSpan now)
    {
        var infection = ent.Comp;

        if (infection.Stage <= 3)
            return HasCureReagents(ent.Owner, infection.CureReagentAmount);

        if (infection.Stage == 4)
        {
            var pressure = _atmos.GetContainingMixture(ent.Owner)?.Pressure ?? 0f;
            if (pressure > Atmospherics.HazardLowPressure)
            {
                infection.LowPressureSince = null; // the 25 seconds must be continuous
                return false;
            }

            infection.LowPressureSince ??= now;
            return now - infection.LowPressureSince.Value >= infection.LowPressureCureTime;
        }

        return false; // stage V is incurable
    }

    private bool HasCureReagents(EntityUid uid, float amount)
    {
        if (!TryComp<BloodstreamComponent>(uid, out var blood) || blood.BloodSolution is not { } solution)
            return false;

        var contents = solution.Comp.Solution;
        return contents.GetTotalPrototypeQuantity("Dylovene") >= amount &&
               contents.GetTotalPrototypeQuantity("Cryoxadone") >= amount;
    }

    private void ApplyStageEffects(Entity<VampireInfectionComponent> ent, TimeSpan now)
    {
        var infection = ent.Comp;

        // Stage I+: slowdown. Re-applied with overlap so it never lapses.
        if (now >= infection.NextSlowRefresh)
        {
            infection.NextSlowRefresh = now + TimeSpan.FromSeconds(5);
            _movement.TryAddMovementSpeedModDuration(ent.Owner, "StatusEffectVampireInfection",
                TimeSpan.FromSeconds(8), 0.95f, 0.95f);
        }

        // Stage II+: sudden bleeding.
        if (infection.Stage >= 2 && now >= infection.NextBleed)
        {
            infection.NextBleed = now + TimeSpan.FromSeconds(_random.Next(20, 41));
            _bloodstream.TryModifyBleedAmount(ent.Owner, 1f);
            _popup.PopupEntity(Loc.GetString("vampire-infection-bleeding"), ent.Owner, ent.Owner, PopupType.SmallCaution);
        }

        // Stage III+: drowsiness (blurs vision and randomly puts the carrier to sleep).
        if (infection.Stage >= 3 && now >= infection.NextDrowsy)
        {
            infection.NextDrowsy = now + TimeSpan.FromSeconds(10);
            _status.TryAddStatusEffectDuration(ent.Owner, "StatusEffectDrowsiness", TimeSpan.FromSeconds(12));
        }
    }

    private void Cure(EntityUid uid)
    {
        RemComp<VampireInfectionComponent>(uid);
        EnsureComp<VampireInfectionImmunityComponent>(uid);
        _popup.PopupEntity(Loc.GetString("vampire-infection-cured"), uid, uid, PopupType.Medium);
    }

    /// <summary>Turns the entity into a vampire right now (used by the infection and by the admin command).</summary>
    public void MakeVampire(EntityUid uid)
    {
        RemComp<VampireInfectionComponent>(uid);
        RemComp<VampireInfectionImmunityComponent>(uid);
        EntityManager.AddComponents(uid, _proto.Index(TransformComponents), removeExisting: false);

        // The satiation is created by SatiationGrant; start low so the first blood has to be earned.
        if (TryComp<SatiationComponent>(uid, out var satiation))
            _satiation.SetValue((uid, satiation), BloodType, StartingBlood);

        _popup.PopupEntity(Loc.GetString("vampire-infection-transformed"), uid, uid, PopupType.LargeCaution);
    }
}
