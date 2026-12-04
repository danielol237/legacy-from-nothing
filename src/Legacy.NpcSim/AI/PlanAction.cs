using Legacy.NpcSim;
using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.AI;

public sealed class PlanAction
{
    public string Name { get; set; } = string.Empty;
    public Func<World, NpcRecord, bool>? Precondition { get; set; }
    public Action<World, NpcRecord>? Effect { get; set; }
    public float Cost { get; set; } = 1f;
}
