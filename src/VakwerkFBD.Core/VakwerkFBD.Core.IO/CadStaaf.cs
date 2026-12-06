using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.IO;

public record CadStaaf(Member Mem, string Naam, string Profiel, double H, double B, double T, Vec3 A, Vec3 E, Vec3 P1, Vec3 P2, double L, string Vorm = "koker");
