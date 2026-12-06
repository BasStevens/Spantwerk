using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Sterkte;

public static class MateriaalAdvies
{
	public static Advies Bereken(Truss t, IReadOnlyDictionary<Member, double> krachten, Materiaal mat, IEnumerable<string>? families = null, double beta = 1.0, double utilMax = 1.0, bool uitgebreid = false, bool zetProfielen = true)
	{
		string[] array = (families ?? Array.Empty<string>()).ToArray();
		if (mat.Project)
		{
			array = ((array.Length != 0 && array.All((string f) => f.StartsWith("Plaat"))) ? array : Profielen.FamiliesGesloten);
		}
		else if (array.Length == 0 || array.Any((string f) => f.StartsWith("Plaat")))
		{
			array = Profielen.Families;
		}
		Gat gat = StaafToets.GatStandaard(mat);
		Advies advies = new Advies
		{
			Mat = mat,
			Families = array,
			Beta = beta,
			Uitgebreid = uitgebreid
		};
		foreach (Member member in t.Members)
		{
			double num = t.Length(member);
			double n = (krachten.TryGetValue(member, out var value) ? value : 0.0);
			ToetsResultaat toetsResultaat = StaafToets.Kies(mat, n, num, beta, array, utilMax, gat, uitgebreid);
			advies.Rijen.Add(new AdviesRij(member, n, num, toetsResultaat));
			if (toetsResultaat == null)
			{
				advies.Ontbreekt.Add(member);
				continue;
			}
			advies.Totaal += toetsResultaat.Massa * num;
			if (zetProfielen)
			{
				t.Profiles[member] = toetsResultaat.Prof.Naam;
			}
		}
		foreach (Profiel item in Profielen.Alle)
		{
			if (!StaafToets.Toegestaan(item, mat, array, uitgebreid))
			{
				continue;
			}
			bool flag = true;
			foreach (Member member2 in t.Members)
			{
				ToetsResultaat toetsResultaat2 = StaafToets.Toets(item, mat, krachten.TryGetValue(member2, out var value2) ? value2 : 0.0, t.Length(member2), beta, gat);
				if (toetsResultaat2.Util > utilMax || !toetsResultaat2.LamOk || !toetsResultaat2.Toegestaan)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				advies.Uniform = item;
				break;
			}
		}
		if (advies.Uniform != null)
		{
			advies.UniformMassa = advies.Uniform.A * 1E-06 * mat.Rho * t.Members.Sum((Member m) => t.Length(m));
		}
		return advies;
	}

	public static Advies Toets(Truss t, IReadOnlyDictionary<Member, double> krachten, Materiaal mat, double beta = 1.0)
	{
		Gat gat = StaafToets.GatStandaard(mat);
		Advies advies = new Advies
		{
			Mat = mat,
			Beta = beta
		};
		foreach (Member member in t.Members)
		{
			double num = t.Length(member);
			double n = (krachten.TryGetValue(member, out var value) ? value : 0.0);
			Profiel profiel = (t.Profiles.TryGetValue(member, out string value2) ? Profielen.Zoek(value2) : null);
			ToetsResultaat toetsResultaat = ((profiel == null) ? null : StaafToets.Toets(profiel, MateriaalVan(profiel, mat), n, num, beta, gat));
			advies.Rijen.Add(new AdviesRij(member, n, num, toetsResultaat));
			if (toetsResultaat == null)
			{
				advies.Ontbreekt.Add(member);
			}
			else
			{
				advies.Totaal += toetsResultaat.Massa * num;
			}
		}
		return advies;
	}

	public static Materiaal MateriaalVan(Profiel p, Materiaal standaard)
	{
		if (p.MatKey == null || !Materialen.TryGet(p.MatKey, out Materiaal m))
		{
			return standaard;
		}
		return m;
	}
}
