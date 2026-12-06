using System;
using System.Collections.Generic;
using System.Linq;

namespace VakwerkFBD.Core.Sterkte;

public static class StaafToets
{
	public record Torsie(double It, double Iw, double Y0, double ISym, double I02);

	public const double GammaM0 = 1.0;

	public const double GammaM1 = 1.0;

	public const double GammaM2Net = 1.25;

	public const double GammaM2 = 1.25;

	public const double LambdaMaxDruk = 180.0;

	public const double LambdaMaxTrek = 250.0;

	public const bool KokerPlat = false;

	public const double NNul = 1E-09;

	public static double BucklingChi(double lamBar, double alpha, double lam0 = 0.2)
	{
		if (lamBar <= lam0)
		{
			return 1.0;
		}
		double num = 0.5 * (1.0 + alpha * (lamBar - lam0) + lamBar * lamBar);
		return Math.Min(1.0 / (num + Math.Sqrt(Math.Max(num * num - lamBar * lamBar, 0.0))), 1.0);
	}

	public static Klasse DoorsnedeKlasse(Profiel p, Materiaal mat)
	{
		double a = p.A;
		double t = p.T;
		if (p.Project || p.Aeff.HasValue || t == 0.0)
		{
			double num = p.Aeff ?? a;
			return new Klasse((num < a - 1E-09) ? 4 : 3, num, Toegestaan: true, "projectprofiel");
		}
		bool flag = p.Fam.StartsWith("CHS");
		double fy = mat.Fy;
		if (mat.IsAlu)
		{
			double num2 = Math.Sqrt(250.0 / fy);
			double[] array = new double[3]
			{
				11.0 * num2,
				16.0 * num2,
				22.0 * num2
			};
			List<(double, double)> list = new List<(double, double)>();
			if (flag)
			{
				list.Add((3.0 * Math.Sqrt(p.H / t), a));
			}
			else
			{
				(double, double) tuple = ((p.H - 2.0 * t) / t, (p.H - 2.0 * t) * t);
				(double, double) tuple2 = ((p.B - 2.0 * t) / t, (p.B - 2.0 * t) * t);
				list.AddRange(new (double, double)[4] { tuple, tuple, tuple2, tuple2 });
			}
			int num3 = 1;
			double num4 = a;
			foreach (var item3 in list)
			{
				double item = item3.Item1;
				double item2 = item3.Item2;
				int num5 = ((item <= array[0]) ? 1 : ((item <= array[1]) ? 2 : ((item <= array[2]) ? 3 : 4)));
				num3 = Math.Max(num3, num5);
				if (num5 == 4)
				{
					if (flag)
					{
						return new Klasse(4, a, Toegestaan: false, $"buis klasse 4 (beta={item:0.0} > {array[2]:0.0}): niet toegelaten");
					}
					double num6 = item / num2;
					double num7 = Math.Min(1.0, 32.0 / num6 - 220.0 / (num6 * num6));
					num4 -= (1.0 - num7) * item2;
				}
			}
			return new Klasse(num3, num4, Toegestaan: true, $"klasse {num3}" + ((num3 == 4) ? $", Aeff/A = {num4 / a:0.00}" : ""));
		}
		double num8 = Math.Sqrt(235.0 / fy);
		if (flag)
		{
			double num9 = p.H / t;
			int num10 = ((num9 <= 50.0 * num8 * num8) ? 1 : ((num9 <= 70.0 * num8 * num8) ? 2 : ((num9 <= 90.0 * num8 * num8) ? 3 : 4)));
			if (num10 == 4)
			{
				return new Klasse(4, a, Toegestaan: false, $"buis klasse 4 (d/t={num9:0} > {90.0 * num8 * num8:0}): EN 1993-1-6 nodig, niet toegelaten");
			}
			return new Klasse(num10, a, Toegestaan: true, $"klasse {num10}");
		}
		int num11 = 1;
		double num12 = a;
		double[] array2 = new double[4] { p.H, p.H, p.B, p.B };
		for (int i = 0; i < array2.Length; i++)
		{
			double num13 = array2[i] - 3.0 * t;
			double num14 = num13 / t;
			int num15 = ((num14 <= 33.0 * num8) ? 1 : ((num14 <= 38.0 * num8) ? 2 : ((num14 <= 42.0 * num8) ? 3 : 4)));
			num11 = Math.Max(num11, num15);
			if (num15 == 4)
			{
				double num16 = num14 / (28.4 * num8 * 2.0);
				double num17 = ((num16 > 0.673) ? Math.Min(1.0, (num16 - 0.22) / (num16 * num16)) : 1.0);
				num12 -= (1.0 - num17) * num13 * t;
			}
		}
		return new Klasse(num11, num12, Toegestaan: true, $"klasse {num11}" + ((num11 == 4) ? $", Aeff/A = {num12 / a:0.00}" : ""));
	}

	public static double NettoOppervlak(Profiel p, Gat? gat)
	{
		if ((object)gat == null || p.T == 0.0)
		{
			return p.A;
		}
		double num = 2.0 * gat.D0 * p.T;
		if (gat.Snedes == 2)
		{
			num += 2.0 * (gat.Tp + 2.0) * p.T;
		}
		return Math.Max(p.A - num, 0.0);
	}

	public static Torsie? TorsieEigenschappen(Profiel p)
	{
		double t = p.T;
		double h = p.H;
		double b = p.B;
		double it;
		double iw;
		double num2;
		double iSym;
		if (p.Vorm == "hoek")
		{
			double num = h - t;
			it = 2.0 * num * t * t * t / 3.0;
			iw = 0.0;
			num2 = num * Math.Sqrt(2.0) / 4.0;
			iSym = p.Iy;
		}
		else
		{
			if (!(p.Vorm == "U"))
			{
				return null;
			}
			double num3 = h - t;
			double num4 = b - t;
			it = (num3 + 2.0 * num4) * t * t * t / 3.0;
			double num5 = 3.0 * num4 * num4 / (6.0 * num4 + num3);
			num2 = num4 * num4 / (2.0 * num4 + num3) + num5;
			iw = t * num4 * num4 * num4 * num3 * num3 * (3.0 * num4 + 2.0 * num3) / (12.0 * (6.0 * num4 + num3));
			iSym = t * num3 * num3 * num3 / 12.0 + 2.0 * num4 * t * (num3 / 2.0) * (num3 / 2.0);
		}
		double i = (p.Iy + p.Iz) / p.A + num2 * num2;
		return new Torsie(it, iw, num2, iSym, i);
	}

	public static (double NcrT, double NcrTF)? Wringknik(Profiel p, double E, double Lmm, double nu = 0.3)
	{
		Torsie torsie = TorsieEigenschappen(p);
		if ((object)torsie == null || Lmm <= 0.0)
		{
			return null;
		}
		double num = (E / (2.0 * (1.0 + nu)) * torsie.It + 9.869604401089358 * E * torsie.Iw / (Lmm * Lmm)) / torsie.I02 / 1000.0;
		double num2 = 9.869604401089358 * E * torsie.ISym / (Lmm * Lmm) / 1000.0;
		double num3 = 1.0 - torsie.Y0 * torsie.Y0 / torsie.I02;
		double num4 = num / num2;
		double item = num2 / (2.0 * num3) * (1.0 + num4 - Math.Sqrt((1.0 - num4) * (1.0 - num4) + 4.0 * (torsie.Y0 * torsie.Y0 / torsie.I02) * num4));
		return (num, item);
	}

	public static (double e, double W) Excentriciteit(Profiel p, double? tp = null)
	{
		double t = p.T;
		double h = p.H;
		double b = p.B;
		double num = tp ?? t;
		if (p.Vorm == "hoek")
		{
			double num2 = h - t;
			double num3 = num2 / 4.0;
			double num4 = t * num2 * num2 * num2 / 12.0 + num2 * t * (num2 / 2.0 - num3) * (num2 / 2.0 - num3) + num2 * t * num3 * num3;
			return (e: num3 + t / 2.0 + num / 2.0, W: num4 / (num2 - num3 + t / 2.0));
		}
		if (p.Vorm == "U")
		{
			double num5 = h - t;
			double num6 = b - t;
			double num7 = num6 * num6 / (2.0 * num6 + num5);
			double num8 = num5 * t * num7 * num7 + 2.0 * (t * num6 * num6 * num6 / 12.0 + num6 * t * (num6 / 2.0 - num7) * (num6 / 2.0 - num7));
			return (e: num7 + t / 2.0 + num / 2.0, W: num8 / (num6 - num7 + t / 2.0));
		}
		if (p.Vorm == "koker")
		{
			double num9 = Math.Min(p.Iy, p.Iz);
			return (e: b / 2.0 + num / 2.0, W: num9 / (b / 2.0));
		}
		if (p.Vorm == "strip")
		{
			return (e: t / 2.0 + num / 2.0, W: p.Imin / (t / 2.0));
		}
		return (e: 0.0, W: 1.0);
	}

	public static double DrukMetExcentriciteit(double Nb, double Ncr, double e, double W, double fy)
	{
		if (e <= 0.0 || Nb <= 0.0)
		{
			return Nb;
		}
		double num = 0.0;
		double num2 = Math.Min(Nb, 0.999 * Ncr);
		for (int i = 0; i < 60; i++)
		{
			double num3 = (num + num2) / 2.0;
			if (num3 / Nb + num3 * 1000.0 * e / (W * fy * Math.Max(1.0 - num3 / Ncr, 1E-09)) <= 1.0)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		return num;
	}

	public static double? AansluitingExcentrisch(Profiel p, int d, int n, double fu)
	{
		double t = p.T;
		double h = p.H;
		double num = (double)d + 1.0;
		if (p.Vorm == "hoek")
		{
			double num2 = p.A - num * t;
			double num3 = Math.Max(2.2 * num, 3.0 * (num - 0.5));
			if (n <= 1)
			{
				double num4 = (h - t) / 2.0;
				return 2.0 * Math.Max(num4 - 0.5 * num, 0.0) * t * fu / 1.25 / 1000.0;
			}
			return ((n == 2) ? (0.4 + 0.3 * Math.Min(Math.Max((num3 - 2.5 * num) / (2.5 * num), 0.0), 1.0)) : (0.5 + 0.2 * Math.Min(Math.Max((num3 - 2.5 * num) / (2.5 * num), 0.0), 1.0))) * num2 * fu / 1.25 / 1000.0;
		}
		if (p.Vorm == "U")
		{
			double num5 = (h - t) * t;
			double num6 = p.A - num5;
			double num7 = num5 - num * t + 0.5 * num6;
			return 0.9 * num7 * fu / 1.25 / 1000.0;
		}
		if (p.Vorm == "strip")
		{
			return 0.9 * Math.Max(p.H - num, 0.0) * t * fu / 1.25 / 1000.0;
		}
		if (p.Vorm == "2L" || p.Vorm == "2U")
		{
			return 0.9 * Math.Max(p.A - 2.0 * num * t, 0.0) * fu / 1.25 / 1000.0;
		}
		return null;
	}

	public static ToetsResultaat Toets(Profiel p, Materiaal mat, double N, double L, double beta = 1.0, Gat? gat = null, int nBouten = 2, int dBout = 4)
	{
		double fy = mat.Fy;
		double e = mat.E;
		double a = p.A;
		double i = p.I;
		bool flag = N > 1E-09;
		Klasse klasse = DoorsnedeKlasse(p, mat);
		double num = (flag ? a : (p.Aeff ?? klasse.Aeff));
		double num2 = beta * L * 1000.0;
		double num3 = ((i > 0.0) ? (num2 / i) : 1000000000.0);
		double num4 = ((e > 0.0) ? (Math.PI * Math.Sqrt(e / fy)) : 1.0);
		double num5 = ((num4 > 0.0) ? (num3 / num4) : 1000000000.0) * Math.Sqrt(num / a);
		double num6 = num * fy / 1.0 / 1000.0;
		double num7 = BucklingChi(num5, mat.Alpha, mat.Lam0);
		double num8 = num7 * num * fy / 1.0 / 1000.0;
		double ncr = ((num2 > 0.0) ? (9.869604401089358 * e * p.Imin / (num2 * num2) / 1000.0) : 1000000000.0);
		double? num9 = null;
		double? num10 = null;
		double? ncrT = null;
		if (!flag && p.Project && (p.Vorm == "U" || p.Vorm == "hoek"))
		{
			(double, double)? tuple = Wringknik(p, e, num2, (e < 100000.0) ? 0.33 : 0.3);
			if (tuple.HasValue)
			{
				(double, double) value = tuple.Value;
				double item = value.Item1;
				double item2 = value.Item2;
				double num11 = Math.Min(item, item2);
				ncrT = num11;
				double lamBar = Math.Sqrt(num * fy / 1000.0 / Math.Max(num11, 1E-09));
				num10 = BucklingChi(lamBar, Math.Max(mat.Alpha, 0.34), mat.Lam0);
				num9 = num10 * num * fy / 1.0 / 1000.0;
			}
		}
		string text = "knik";
		if (!flag && p.Project && (p.Vorm == "U" || p.Vorm == "hoek" || p.Vorm == "koker" || p.Vorm == "strip"))
		{
			if (p.Vorm == "hoek" && nBouten >= 2)
			{
				double num12 = BucklingChi(0.35 + 0.7 * num5, mat.Alpha, mat.Lam0);
				num8 = num12 * num * fy / 1.0 / 1000.0;
				num7 = num12;
				text = "knik (BB.1.2)";
			}
			else
			{
				(double e, double W) tuple2 = Excentriciteit(p);
				double item3 = tuple2.e;
				double item4 = tuple2.W;
				double num13 = DrukMetExcentriciteit(num8, ncr, item3, item4, fy);
				if (num13 < num8 - 1E-12)
				{
					num7 = num7 * num13 / Math.Max(num8, 1E-12);
					num8 = num13;
					text = "knik + excentriciteit";
				}
			}
		}
		if (num9.HasValue)
		{
			double valueOrDefault = num9.GetValueOrDefault();
			if (valueOrDefault < num8)
			{
				num8 = valueOrDefault;
				num7 = num10.Value;
				text = "wringknik";
			}
		}
		double num14 = a;
		double? nu = null;
		if (flag && (object)gat != null && mat.Fu > 0.0 && !mat.Project)
		{
			num14 = NettoOppervlak(p, gat);
			nu = 0.9 * num14 * mat.Fu / 1.25 / 1000.0;
		}
		else
		{
			bool flag2 = flag && p.Project;
			if (flag2)
			{
				bool flag3;
				switch (p.Vorm)
				{
				case "U":
				case "hoek":
				case "strip":
				case "2L":
				case "2U":
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = flag3;
			}
			if (flag2 && mat.Fu > 0.0)
			{
				nu = AansluitingExcentrisch(p, dBout, nBouten, mat.Fu);
			}
		}
		double num15;
		if (!flag)
		{
			num15 = num8;
		}
		else if (nu.HasValue)
		{
			double valueOrDefault2 = nu.GetValueOrDefault();
			num15 = Math.Min(num6, valueOrDefault2);
		}
		else
		{
			num15 = num6;
		}
		double num16 = num15;
		string text2;
		if (flag)
		{
			if (nu.HasValue)
			{
				double valueOrDefault3 = nu.GetValueOrDefault();
				if (valueOrDefault3 < num6)
				{
					text2 = (p.Project ? "aansluiting (excentrisch)" : "netto doorsnede");
					goto IL_0587;
				}
			}
			text2 = "vloei";
			goto IL_0587;
		}
		string maatgevend;
		if (num7 < 1.0)
		{
			maatgevend = ((klasse.Nr == 4) ? "plooi+" : "") + text;
		}
		else
		{
			maatgevend = ((klasse.Nr == 4) ? "plooien" : "vloei");
		}
		goto IL_05cf;
		IL_0587:
		maatgevend = text2;
		goto IL_05cf;
		IL_05cf:
		double num17 = ((num16 > 0.0) ? (Math.Abs(N) / num16) : 9.99);
		double num18 = (flag ? 250.0 : 180.0);
		if (num3 >= 0.9 * num18 && num17 < 0.5)
		{
			maatgevend = "slankheid";
		}
		bool flag4 = klasse.Toegestaan | flag;
		return new ToetsResultaat
		{
			Prof = p,
			Trek = flag,
			N = N,
			L = L,
			Lam = num3,
			LamBar = num5,
			Chi = num7,
			Toegestaan = flag4,
			Npl = num6,
			Nb = num8,
			Ncr = ncr,
			Cap = num16,
			Util = num17,
			LamOk = (num3 <= num18),
			LamLim = num18,
			Ok = ((num17 <= 1.0 && num3 <= num18) & flag4),
			KlasseNr = klasse.Nr,
			Aeff = num,
			Anet = num14,
			Nu = nu,
			Maatgevend = maatgevend,
			KlasseTekst = klasse.Tekst,
			Knikvorm = text,
			NcrT = ncrT,
			Massa = p.A * 1E-06 * mat.Rho
		};
	}

	public static bool Toegestaan(Profiel p, Materiaal mat, IEnumerable<string> families, bool uitgebreid = false)
	{
		if (!families.Contains(p.Fam) || p.Project != mat.Project)
		{
			return false;
		}
		if (p.MatKey != null && p.MatKey != mat.Naam)
		{
			return false;
		}
		if (!uitgebreid)
		{
			return !p.Ext;
		}
		return true;
	}

	public static ToetsResultaat? Kies(Materiaal mat, double N, double L, double beta, IReadOnlyCollection<string> families, double utilMax, Gat? gat, bool uitgebreid)
	{
		ToetsResultaat toetsResultaat = null;
		foreach (Profiel item in Profielen.Alle)
		{
			if (Toegestaan(item, mat, families, uitgebreid))
			{
				ToetsResultaat toetsResultaat2 = Toets(item, mat, N, L, beta, gat);
				if (toetsResultaat2.Util <= utilMax && toetsResultaat2.LamOk && toetsResultaat2.Toegestaan && (toetsResultaat == null || toetsResultaat2.Massa < toetsResultaat.Massa * 0.999999999))
				{
					toetsResultaat = toetsResultaat2;
				}
			}
		}
		return toetsResultaat;
	}

	public static Gat? GatStandaard(Materiaal mat)
	{
		if (!mat.Project)
		{
			return new Gat(10, 11.0, 8.0, 2);
		}
		return null;
	}
}
