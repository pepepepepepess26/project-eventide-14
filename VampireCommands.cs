using Content.Shared.Administration;
using Content.Shared.Vampire.Components;
using Robust.Shared.Console;

namespace Content.Server.Vampire;

[AdminCommand(AdminFlags.Fun)]
public sealed partial class VampireInfectCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entManager = default!;

    public string Command => "vampireinfect";
    public string Description => "Starts the five-stage vampire infection on an entity.";
    public string Help => "vampireinfect <entity uid>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !NetEntity.TryParse(args[0], out var netId) || !_entManager.TryGetEntity(netId, out var uid))
        {
            shell.WriteLine(Help);
            return;
        }

        var infected = _entManager.System<VampireInfectionSystem>().TryInfect(uid.Value);
        shell.WriteLine(infected ? "Infection started." : "Target is immune, already infected or already a vampire.");
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class VampireMakeCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entManager = default!;

    public string Command => "vampiremake";
    public string Description => "Turns an entity into a vampire immediately.";
    public string Help => "vampiremake <entity uid>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !NetEntity.TryParse(args[0], out var netId) || !_entManager.TryGetEntity(netId, out var uid))
        {
            shell.WriteLine(Help);
            return;
        }

        if (_entManager.HasComponent<VampireComponent>(uid.Value))
        {
            shell.WriteLine("Already a vampire.");
            return;
        }

        _entManager.System<VampireInfectionSystem>().MakeVampire(uid.Value);
        shell.WriteLine("Done.");
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class VampireRestoreCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entManager = default!;

    public string Command => "vampirerestore";
    public string Description => "Removes the metamorphosis forms and restores the normal body.";
    public string Help => "vampirerestore <entity uid>";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !NetEntity.TryParse(args[0], out var netId) || !_entManager.TryGetEntity(netId, out var uid))
        {
            shell.WriteLine(Help);
            return;
        }

        _entManager.System<VampireMetamorphosisSystem>().Restore(uid.Value);
        shell.WriteLine("Done.");
    }
}
