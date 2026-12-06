using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class BasePlate
{
	[JsonPropertyName("naam")]
	public string Naam { get; set; } = "";

	[JsonPropertyName("x0")]
	public double X0 { get; set; }

	[JsonPropertyName("x1")]
	public double X1 { get; set; }
}
