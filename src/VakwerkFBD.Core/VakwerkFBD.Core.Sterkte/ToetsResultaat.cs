namespace VakwerkFBD.Core.Sterkte;

public class ToetsResultaat
{
	public Profiel Prof { get; init; }

	public bool Trek { get; init; }

	public double N { get; init; }

	public double L { get; init; }

	public double Lam { get; init; }

	public double LamBar { get; init; }

	public double Chi { get; init; }

	public bool Toegestaan { get; init; }

	public double Npl { get; init; }

	public double Nb { get; init; }

	public double Ncr { get; init; }

	public double Cap { get; init; }

	public double Util { get; init; }

	public bool LamOk { get; init; }

	public double LamLim { get; init; }

	public bool Ok { get; init; }

	public int KlasseNr { get; init; }

	public double Aeff { get; init; }

	public double Anet { get; init; }

	public double? Nu { get; init; }

	public string Maatgevend { get; init; } = "";

	public string KlasseTekst { get; init; } = "";

	public string Knikvorm { get; init; } = "";

	public double? NcrT { get; init; }

	public double Massa { get; init; }
}
