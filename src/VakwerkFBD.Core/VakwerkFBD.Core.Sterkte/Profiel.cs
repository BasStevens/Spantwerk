namespace VakwerkFBD.Core.Sterkte;

public class Profiel
{
	public string Naam { get; init; } = "";

	public string Fam { get; init; } = "";

	public string Vorm { get; init; } = "koker";

	public double A { get; init; }

	public double Iy { get; init; }

	public double Iz { get; init; }

	public double Imin { get; init; }

	public double I { get; init; }

	public double H { get; init; }

	public double B { get; init; }

	public double T { get; init; }

	public double? Aeff { get; init; }

	public bool Project { get; init; }

	public string? MatKey { get; init; }

	public double Strook { get; init; }

	public bool Open { get; init; }

	public bool Ext { get; init; }

	public int Pieces { get; init; } = 1;

	public double MassaPerM(Materiaal m)
	{
		return A * 1E-06 * m.Rho;
	}

	public override string ToString()
	{
		return Naam;
	}
}
