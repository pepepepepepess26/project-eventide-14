using Content.Server.Objectives.Components;
using Content.Shared.Objectives.Components;

namespace Content.Server.Objectives.Components
{
    /// <summary>Requires the vampire to have bitten X different victims. The count is stored on the mind.</summary>
    [RegisterComponent]
    public sealed partial class VampireBiteCountConditionComponent : Component;

    /// <summary>Lives on the mind and counts successful bites.</summary>
    [RegisterComponent]
    public sealed partial class VampireMindTrackerComponent : Component
    {
        [DataField]
        public int Bites;
    }
}

namespace Content.Server.Objectives.Systems
{
    public sealed partial class VampireObjectiveSystem : EntitySystem
    {
        [Dependency] private NumberObjectiveSystem _number = default!;

        public override void Initialize()
        {
            base.Initialize();
            SubscribeLocalEvent<VampireBiteCountConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
        }

        private void OnGetProgress(Entity<VampireBiteCountConditionComponent> ent, ref ObjectiveGetProgressEvent args)
        {
            var target = _number.GetTarget(ent);
            if (target <= 0)
            {
                args.Progress = 1f;
                return;
            }

            var bites = TryComp<VampireMindTrackerComponent>(args.MindId, out var tracker) ? tracker.Bites : 0;
            args.Progress = bites >= target ? 1f : (float) bites / target;
        }
    }
}
