using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Movement.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Store;
using Content.Shared.Store.Components;
using Content.Shared.Vampire;
using Content.Shared.Vampire.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Vampire;

/// <summary>
/// Keeps ONE blood pool for both the shop and ability costs.
/// Abilities spend the BloodVampire satiation (via ActionRequirements in YAML).
/// The shop spends the VampireBlood currency. We mirror the satiation into the store balance
/// and, when the shop balance drops (a purchase), take the same amount from the satiation.
/// </summary>
public sealed partial class VampireBloodSystem : EntitySystem
{
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private MovementModStatusSystem _movement = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";
    private static readonly ProtoId<CurrencyPrototype> Currency = "VampireBlood";

    private TimeSpan _nextSync;
    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(0.25);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireComponent, VampireBloodDashActionEvent>(OnDash);
        SubscribeLocalEvent<VampireComponent, VampireBloodRegenerationActionEvent>(OnRegen);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextSync)
            return;
        _nextSync = _timing.CurTime + SyncInterval;

        var query = EntityQueryEnumerator<VampireComponent, StoreComponent, SatiationComponent>();
        while (query.MoveNext(out var uid, out var vampire, out var store, out var satiation))
        {
            Sync((uid, vampire), (uid, store), (uid, satiation));
        }
    }

    private void Sync(Entity<VampireComponent> vampire, Entity<StoreComponent> store, Entity<SatiationComponent> satiation)
    {
        store.Comp.Balance.TryGetValue(Currency, out var rawBalance);
        var balance = rawBalance.Int();

        // The shop balance went down since last sync: that was a purchase, charge the blood pool.
        if (vampire.Comp.LastBalance >= 0 && balance != vampire.Comp.LastBalance)
            _satiation.ModifyValue(satiation, BloodType, balance - vampire.Comp.LastBalance);

        if (_satiation.GetValueOrNull(satiation, BloodType) is not { } blood)
            return;

        // An empty blood pool slowly poisons the vampire.
        if (blood <= 0f && _timing.CurTime >= vampire.Comp.NextStarve)
        {
            vampire.Comp.NextStarve = _timing.CurTime + TimeSpan.FromSeconds(3);
            var starve = new DamageSpecifier();
            starve.DamageDict["Poison"] = FixedPoint2.New(2);
            _damageable.TryChangeDamage(vampire.Owner, starve, ignoreResistances: true);
        }

        var shown = (int) MathF.Floor(blood);
        if (shown == balance && vampire.Comp.LastBalance == shown)
            return;

        store.Comp.Balance[Currency] = FixedPoint2.New(shown);
        vampire.Comp.LastBalance = shown;
        Dirty(store);
    }

    private void OnDash(Entity<VampireComponent> ent, ref VampireBloodDashActionEvent args)
    {
        _movement.TryAddMovementSpeedModDuration(
            ent.Owner,
            "StatusEffectVampireDash",
            ent.Comp.DashDuration,
            ent.Comp.DashSpeedModifier,
            ent.Comp.DashSpeedModifier);
        args.Handled = true;
    }

    private void OnRegen(Entity<VampireComponent> ent, ref VampireBloodRegenerationActionEvent args)
    {
        var heal = VampireDamage.Heal(ent.Comp.RegenBrute, ent.Comp.RegenBurn, ent.Comp.RegenToxin);
        _damageable.TryChangeDamage(ent.Owner, heal, ignoreResistances: true, origin: ent.Owner);
        args.Handled = true;
    }
}
