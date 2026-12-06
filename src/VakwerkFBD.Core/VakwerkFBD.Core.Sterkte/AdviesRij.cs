using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Sterkte;

public record AdviesRij(Member Mem, double N, double L, ToetsResultaat? Res);
