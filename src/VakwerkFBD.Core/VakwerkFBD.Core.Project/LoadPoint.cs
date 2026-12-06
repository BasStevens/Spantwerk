using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class LoadPoint
{
	[JsonPropertyName("soort")]
	public string Soort { get; set; } = "haak";

	[JsonPropertyName("x")]
	public double X { get; set; }

	[JsonPropertyName("dx")]
	public double Dx { get; set; }

	[JsonPropertyName("y_min")]
	public double YMin { get; set; }

	[JsonPropertyName("naam")]
	public string Naam { get; set; } = "";
}
