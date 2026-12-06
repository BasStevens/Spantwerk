using System.Collections.Generic;
using System.Linq;

namespace VakwerkFBD.Core.Sterkte;

public static class Materialen
{
	public const string AluProject = "Aluminium 1050A-H14 (project)";

	public const string StaalProject = "Staal DC01 (project)";

	public static readonly IReadOnlyList<Materiaal> Alle = new List<Materiaal>
	{
		new Materiaal
		{
			Naam = "S235 staal (koudgevormd)",
			Fy = 235.0,
			Fu = 360.0,
			Soort = "staal",
			E = 210000.0,
			Rho = 7850.0,
			Alpha = 0.49,
			Lam0 = 0.2,
			Kleur = "#4a6fa5",
			Opmerking = "Standaard constructiestaal, koudgevormde buis (kromme c)"
		},
		new Materiaal
		{
			Naam = "S355 staal (koudgevormd)",
			Fy = 355.0,
			Fu = 470.0,
			Soort = "staal",
			E = 210000.0,
			Rho = 7850.0,
			Alpha = 0.49,
			Lam0 = 0.2,
			Kleur = "#2f4f7f",
			Opmerking = "Hogere sterkte, zelfde stijfheid - loont bij trek, niet bij knik"
		},
		new Materiaal
		{
			Naam = "S235 staal (warmgewalst)",
			Fy = 235.0,
			Fu = 360.0,
			Soort = "staal",
			E = 210000.0,
			Rho = 7850.0,
			Alpha = 0.21,
			Lam0 = 0.2,
			Kleur = "#5b8bbf",
			Opmerking = "Warmgewalste holle sectie, gunstiger knikkromme a"
		},
		new Materiaal
		{
			Naam = "S355 staal (warmgewalst)",
			Fy = 355.0,
			Fu = 470.0,
			Soort = "staal",
			E = 210000.0,
			Rho = 7850.0,
			Alpha = 0.21,
			Lam0 = 0.2,
			Kleur = "#1f3a5f",
			Opmerking = "Beste combinatie sterkte/knik voor zware spanten"
		},
		new Materiaal
		{
			Naam = "Aluminium 6082-T6",
			Fy = 250.0,
			Fu = 290.0,
			Soort = "alu",
			E = 70000.0,
			Rho = 2700.0,
			Alpha = 0.2,
			Lam0 = 0.1,
			Kleur = "#9aa5b1",
			Opmerking = "Licht en corrosievast; 3x slapper -> knik maatgevend"
		},
		new Materiaal
		{
			Naam = "Aluminium 6063-T6",
			Fy = 160.0,
			Fu = 215.0,
			Soort = "alu",
			E = 70000.0,
			Rho = 2700.0,
			Alpha = 0.2,
			Lam0 = 0.1,
			Kleur = "#b9c2cc",
			Opmerking = "Kasprofielen/goten; lage sterkte, zeer goed extrudeerbaar"
		},
		new Materiaal
		{
			Naam = "Aluminium 1050A-H14 (project)",
			Fy = 85.0,
			Fu = 105.0,
			Soort = "alu",
			E = 69000.0,
			Rho = 2705.0,
			Alpha = 0.34,
			Lam0 = 0.1,
			Kleur = "#b9c2cc",
			Project = true,
			Diktes = new double[3] { 1.0, 1.5, 2.0 },
			Code = "AL",
			Opmerking = "Plaat 1000x500, H14: Rp0,2 min. 85, Rm 105-145 N/mm2. Zacht: knik en stuik in de bout maatgevend."
		},
		new Materiaal
		{
			Naam = "Staal DC01 (project)",
			Fy = 200.0,
			Fu = 270.0,
			Soort = "staal",
			E = 210000.0,
			Rho = 7850.0,
			Alpha = 0.49,
			Lam0 = 0.2,
			Kleur = "#4a6fa5",
			Project = true,
			Diktes = new double[2] { 1.0, 1.5 },
			Code = "ST",
			Opmerking = "Koudgewalst DC01 (EN 10130): Re max. 280, Rm 270-410. Ontwerp op Re = 200 (voorzichtig); trekproef geeft de echte waarde."
		}
	};

	public static Materiaal Get(string naam)
	{
		return Alle.FirstOrDefault((Materiaal m) => m.Naam == naam) ?? throw new KeyError("Onbekend materiaal: " + naam);
	}

	public static bool TryGet(string naam, out Materiaal m)
	{
		return (m = Alle.FirstOrDefault((Materiaal y) => y.Naam == naam)) != null;
	}
}
