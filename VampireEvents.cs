using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Vampire;

public sealed partial class VampireBloodDashActionEvent : InstantActionEvent;
public sealed partial class VampireBloodRegenerationActionEvent : InstantActionEvent;
public sealed partial class VampireBloodShieldActionEvent : InstantActionEvent;
public sealed partial class VampireSanguineBurstActionEvent : InstantActionEvent;
public sealed partial class VampireHeartseekerActionEvent : InstantActionEvent;
public sealed partial class VampireMetamorphosisActionEvent : InstantActionEvent;
public sealed partial class VampireKeenSensesActionEvent : InstantActionEvent;
public sealed partial class VampireMistFormActionEvent : InstantActionEvent;
public sealed partial class VampireBloodPactActionEvent : InstantActionEvent;
public sealed partial class VampireBloodEchoActionEvent : InstantActionEvent;

public sealed partial class VampireBiteActionEvent : EntityTargetActionEvent;
public sealed partial class VampireBloodSnareActionEvent : EntityTargetActionEvent;
public sealed partial class VampireThrallActionEvent : EntityTargetActionEvent;
public sealed partial class VampireCrimsonGripActionEvent : EntityTargetActionEvent;

[Serializable, NetSerializable]
public sealed partial class VampireBiteDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class VampireThrallDoAfterEvent : SimpleDoAfterEvent;
