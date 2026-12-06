using System.Windows.Media;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.App;

public record SimRij(string Nr, string Ontwerp, string Profiel, string Metaal, string Massa, string Bezwijk, string Efficientie, string Benut, string Doorbuiging, string Oordeel, Brush Kleur)
{
	public Truss? Model { get; init; }
}
