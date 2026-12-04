namespace TheLastGate.World;

// Priority decides which ground grows over the other where two meet. A lifting ground is brighter along the edge of a
// lower one, and a sunken ground gets an earth bank below any higher ground.
public sealed record GroundKind(string Name, int Priority, bool Lifts = false, bool Sunken = false);
