using Content.Shared.Mind;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Store;
using Robust.Shared.Prototypes;

namespace Content.Server.Store.Conditions;

/// <summary>
/// The buyer must have at least this much vampire blood (0-100) at the moment of purchase.
/// Used for Last Gasp (90) and Thrall Conversion (100). Use "lock: true" to show the listing greyed out.
/// </summary>
public sealed partial class VampireMinBloodCondition : ListingCondition
{
    private static readonly ProtoId<SatiationTypePrototype> BloodType = "VampireBlood";

    [DataField]
    public float Min = 100f;

    public override bool Condition(ListingConditionArgs args)
    {
        var ent = args.EntityManager;

        // The buyer can be the mob itself or its mind.
        var body = args.Buyer;
        if (ent.TryGetComponent<MindComponent>(args.Buyer, out var mind) && mind.OwnedEntity is { } owned)
            body = owned;

        if (!ent.TryGetComponent<SatiationComponent>(body, out var satiation))
            return false;

        var blood = ent.System<SatiationSystem>().GetValueOrNull((body, satiation), BloodType);
        return blood != null && blood.Value >= Min;
    }
}
