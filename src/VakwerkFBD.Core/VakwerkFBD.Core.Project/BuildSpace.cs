using System.Text.Json.Serialization;

namespace VakwerkFBD.Core.Project;

public class BuildSpace
{
	[JsonPropertyName("x0")]
	public double X0 { get; set; }

	[JsonPropertyName("x1")]
	public double X1 { get; set; } = 1.2;

	[JsonPropertyName("y_max")]
	public double YMax { get; set; } = 1.2;
}
