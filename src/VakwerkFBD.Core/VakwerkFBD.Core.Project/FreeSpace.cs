using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class FreeSpace
{
	[JsonPropertyName("naam")]
	public string Naam { get; set; } = "";

	[JsonPropertyName("x0")]
	public double X0 { get; set; }

	[JsonPropertyName("x1")]
	public double X1 { get; set; }

	[JsonPropertyName("y0")]
	public double Y0 { get; set; }

	[JsonPropertyName("y1")]
	public double Y1 { get; set; }
}
