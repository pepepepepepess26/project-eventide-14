using Content.Server.Administration.Managers;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.Mind.Components;
using Content.Shared.Vampire.Components;
using Content.Shared.Verbs;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server.Vampire;

/// <summary>Adds "Make vampire" and "Infect with vampirism" to the admin antag verb category.</summary>
public sealed partial class VampireAdminVerbSystem : EntitySystem
{
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private VampireInfectionSystem _infection = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GetVerbsEvent<Verb>>(OnGetVerbs);
    }

    private void OnGetVerbs(GetVerbsEvent<Verb> args)
    {
        if (!TryComp<ActorComponent>(args.User, out var actor))
            return;

        if (!_adminManager.HasAdminFlag(actor.PlayerSession, AdminFlags.Fun))
            return;

        // Same rule as the other antag verbs: the target must be a player-controlled mob.
        if (!HasComp<MindContainerComponent>(args.Target) || !HasComp<ActorComponent>(args.Target))
            return;

        var target = args.Target;
        if (HasComp<VampireComponent>(target))
            return;

        var makeName = "Сделать вампиром";
        args.Verbs.Add(new Verb
        {
            Text = makeName,
            Category = VerbCategory.Antag,
            Icon = new SpriteSpecifier.Rsi(new ResPath("/Textures/_Eventide/Interface/Actions/vampire.rsi"), "shop"),
            Act = () => _infection.MakeVampire(target),
            Impact = LogImpact.High,
            Message = $"{makeName}: превращает персонажа в вампира сразу, без заражения.",
        });

        var infectName = "Заразить вампиризмом";
        args.Verbs.Add(new Verb
        {
            Text = infectName,
            Category = VerbCategory.Antag,
            Icon = new SpriteSpecifier.Rsi(new ResPath("/Textures/_Eventide/Interface/Actions/vampire.rsi"), "blood_regeneration"),
            Act = () => _infection.TryInfect(target),
            Impact = LogImpact.High,
            Message = $"{infectName}: запускает пятистадийное заражение.",
        });
    }
}
