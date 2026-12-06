using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class Pallet
{
	[JsonPropertyName("breedte")]
	public double Breedte { get; set; } = 1.2;

	[JsonPropertyName("diepte")]
	public double Diepte { get; set; } = 0.8;
}
