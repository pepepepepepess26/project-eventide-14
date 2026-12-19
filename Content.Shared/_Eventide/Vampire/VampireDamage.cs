using Content.Shared.Damage;
using Content.Shared.FixedPoint;

namespace Content.Shared.Vampire;

/// <summary>Helpers for building healing specifiers. DamageDict takes damage TYPES, not groups.</summary>
public static class VampireDamage
{
    private static readonly string[] BruteTypes = { "Blunt", "Slash", "Piercing" };
    private static readonly string[] BurnTypes = { "Heat", "Shock", "Cold", "Caustic" };

    /// <summary>Negative damage (healing). Brute and burn totals are spread evenly over their types.</summary>
    public static DamageSpecifier Heal(float brute, float burn, float toxin = 0f, float air = 0f)
    {
        var spec = new DamageSpecifier();
        Spread(spec, BruteTypes, brute);
        Spread(spec, BurnTypes, burn);
        if (toxin > 0f)
            spec.DamageDict["Poison"] = FixedPoint2.New(-toxin);
        if (air > 0f)
            spec.DamageDict["Asphyxiation"] = FixedPoint2.New(-air);
        return spec;
    }

    private static void Spread(DamageSpecifier spec, string[] types, float total)
    {
        if (total <= 0f)
            return;

        var each = total / types.Length;
        foreach (var type in types)
            spec.DamageDict[type] = FixedPoint2.New(-each);
    }
}
