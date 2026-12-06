using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class CircleSpace
{
	[JsonPropertyName("naam")]
	public string Naam { get; set; } = "";

	[JsonPropertyName("x")]
	public double X { get; set; }

	[JsonPropertyName("y")]
	public double Y { get; set; }

	[JsonPropertyName("d")]
	public double D { get; set; }
}
