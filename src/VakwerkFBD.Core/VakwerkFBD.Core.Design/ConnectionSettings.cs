namespace VakwerkFBD.Core.Design;

public class ConnectionSettings
{
	public int BoltDiameter { get; set; } = 4;

	public int BoltsPerEnd { get; set; } = 2;

	public double BoltFub { get; set; } = 800.0;

	public double EndDistance { get; set; } = 10.0;

	public double HoleClearance { get; set; } = 0.5;

	public double GussetAreaPerEnd { get; set; } = 1200.0;

	public double GussetThickness { get; set; } = 2.0;

	public bool IncludeMass { get; set; } = true;

	public ConnectionSettings Clone()
	{
		return (ConnectionSettings)MemberwiseClone();
	}
}
