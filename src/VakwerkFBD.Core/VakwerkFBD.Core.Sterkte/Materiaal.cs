using System;

namespace VakwerkFBD.Core.Sterkte;

public class Materiaal
{
	public string Naam { get; init; } = "";

	public double Fy { get; set; }

	public double Fu { get; set; }

	public double E { get; set; }

	public double Rho { get; init; }

	public double Alpha { get; init; }

	public double Lam0 { get; init; }

	public string Soort { get; init; } = "staal";

	public string Kleur { get; init; } = "#4a6fa5";

	public string Opmerking { get; init; } = "";

	public bool Project { get; init; }

	public double[] Diktes { get; init; } = Array.Empty<double>();

	public string Code { get; init; } = "";

	public bool IsAlu => Soort == "alu";

	public override string ToString()
	{
		return Naam;
	}
}
