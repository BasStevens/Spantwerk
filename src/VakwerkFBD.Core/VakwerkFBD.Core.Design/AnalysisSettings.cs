namespace VakwerkFBD.Core.Design;

public class AnalysisSettings
{
	public const double G = 9.81;

	public double SafetyFactor { get; set; } = 1.5;

	public double DynamicFactor { get; set; } = 1.0;

	public bool IncludeSelfWeight { get; set; } = true;

	public double Beta { get; set; } = 1.0;

	public double MaxDeflectionMm { get; set; } = 80.0;

	public bool CheckConnections { get; set; } = true;

	public ConnectionSettings Connections { get; set; } = new ConnectionSettings();

	public AnalysisSettings Clone()
	{
		AnalysisSettings analysisSettings = (AnalysisSettings)MemberwiseClone();
		analysisSettings.Connections = Connections.Clone();
		return analysisSettings;
	}
}
