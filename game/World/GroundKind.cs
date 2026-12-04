namespace TheLastGate.World;

public sealed record GroundKind(
    string Name,
    int FirstPiece,
    int EdgePriority,
    bool LiftsItsEdge,
    bool Sunken = false,
    bool Raised = false);
