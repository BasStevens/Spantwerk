using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Solver;

public record Reaction(string Label, string Node, Vec3 Direction, double Value);
