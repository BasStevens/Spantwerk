using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using VakwerkFBD.Core.Project;

namespace VakwerkFBD.Core.Sterkte;

public static class Profielen
{
	public const string FamCHS = "CHS (ronde buis)";

	public const string FamSHS = "SHS (vierkante koker)";

	public const string FamRHS = "RHS (rechth. koker)";

	public const string FamKoker = "Plaat koker (gesloten)";

	public const string FamU = "Plaat U (open)";

	public const string FamHoek = "Plaat hoek L (open)";

	public const string FamStrip = "Plaat strip (vlak)";

	public const string Fam2L = "Plaat 2L (rug aan rug)";

	public const string Fam2U = "Plaat 2U (rug aan rug)";

	public static readonly string[] Families = new string[3] { "CHS (ronde buis)", "SHS (vierkante koker)", "RHS (rechth. koker)" };

	public static readonly string[] FamiliesGesloten = new string[1] { "Plaat koker (gesloten)" };

	public static readonly string[] FamiliesAlle = new string[3] { "Plaat koker (gesloten)", "Plaat U (open)", "Plaat hoek L (open)" };

	public const double PlaatNuttigB = 490.0;

	public const double GapBackToBack = 2.0;

	private static readonly Regex NameRx = new Regex("^(?<code>[A-Z]{2}) (?<shape>koker|U|hoek|strip|2L|2U) (?<d>[0-9.]+(?:x[0-9.]+){1,2})$");

	private static readonly Dictionary<string, Profiel> _custom = new Dictionary<string, Profiel>();

	private static readonly object _lock = new object();

	private static List<Profiel>? _alle;

	private static Dictionary<string, Profiel>? _opNaam;

	public static IReadOnlyList<Profiel> Alle => _alle ?? (_alle = Bouw());

	private static string G(double v)
	{
		return v.ToString("0.######", CultureInfo.InvariantCulture);
	}

	public static (double ro, double ri) TubeRadii(double t)
	{
		double num;
		if (t <= 6.0)
		{
			num = 2.0 * t;
		}
		else
		{
			num = ((t <= 10.0) ? (2.5 * t) : (3.0 * t));
		}
		return (ro: num, ri: Math.Max(num - t, 0.0));
	}

	private static double Rad(double deg)
	{
		return deg * Math.PI / 180.0;
	}

	private static List<(double u, double v)> RoundedRect(double b, double h, double r, int n = 48)
	{
		r = Math.Max(Math.Min(Math.Min(r, b / 2.0), h / 2.0), 0.0);
		if (r == 0.0)
		{
			return new List<(double, double)>
			{
				(b / 2.0, 0.0),
				(b / 2.0, h / 2.0),
				(0.0, h / 2.0),
				((0.0 - b) / 2.0, h / 2.0),
				((0.0 - b) / 2.0, 0.0),
				((0.0 - b) / 2.0, (0.0 - h) / 2.0),
				(0.0, (0.0 - h) / 2.0),
				(b / 2.0, (0.0 - h) / 2.0)
			};
		}
		List<(double u, double v)> pts = new List<(double, double)> { (b / 2.0, 0.0) };
		Boog(b / 2.0 - r, h / 2.0 - r, 0.0, 90.0);
		pts.Add((0.0, h / 2.0));
		Boog((0.0 - b) / 2.0 + r, h / 2.0 - r, 90.0, 180.0);
		pts.Add(((0.0 - b) / 2.0, 0.0));
		Boog((0.0 - b) / 2.0 + r, (0.0 - h) / 2.0 + r, 180.0, 270.0);
		pts.Add((0.0, (0.0 - h) / 2.0));
		Boog(b / 2.0 - r, (0.0 - h) / 2.0 + r, 270.0, 360.0);
		return pts;
		void Boog(double cx, double cy, double a0, double a1)
		{
			for (int i = 0; i <= n; i++)
			{
				double num = Rad(a0 + (a1 - a0) * (double)i / (double)n);
				pts.Add((cx + r * Math.Cos(num), cy + r * Math.Sin(num)));
			}
		}
	}

	private static (double A, double Iy, double Iz) Poly(List<(double u, double v)> pts)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		int count = pts.Count;
		for (int i = 0; i < count; i++)
		{
			(double u, double v) tuple = pts[i];
			double item = tuple.u;
			double item2 = tuple.v;
			(double u, double v) tuple2 = pts[(i + 1) % count];
			double item3 = tuple2.u;
			double item4 = tuple2.v;
			double num4 = item * item4 - item3 * item2;
			num += num4;
			num2 += num4 * (item2 * item2 + item2 * item4 + item4 * item4);
			num3 += num4 * (item * item + item * item3 + item3 * item3);
		}
		return (A: num / 2.0, Iy: num2 / 12.0, Iz: num3 / 12.0);
	}

	public static (double A, double Iy, double Iz) Koker(double h, double b, double t)
	{
		(double ro, double ri) tuple = TubeRadii(t);
		double item = tuple.ro;
		double item2 = tuple.ri;
		(double, double, double) tuple2 = Poly(RoundedRect(b, h, item));
		(double, double, double) tuple3 = Poly(RoundedRect(b - 2.0 * t, h - 2.0 * t, item2));
		return (A: tuple2.Item1 - tuple3.Item1, Iy: tuple2.Item2 - tuple3.Item2, Iz: tuple2.Item3 - tuple3.Item3);
	}

	public static (double A, double I) Buis(double D, double t)
	{
		double num = D - 2.0 * t;
		return (A: Math.PI / 4.0 * (D * D - num * num), I: Math.PI / 64.0 * (Math.Pow(D, 4.0) - Math.Pow(num, 4.0)));
	}

	private static Profiel Standaard(string naam, string fam, double h, double b, double t, bool ext)
	{
		double num;
		double num2;
		double num3;
		if (!(fam == "CHS (ronde buis)"))
		{
			(num, num2, num3) = Koker(h, b, t);
		}
		else
		{
			(double A, double I) tuple2 = Buis(h, t);
			num = tuple2.A;
			num2 = tuple2.I;
			num3 = num2;
		}
		double num4 = Math.Min(num2, num3);
		return new Profiel
		{
			Naam = naam,
			Fam = fam,
			Vorm = ((fam == "CHS (ronde buis)") ? "buis" : "koker"),
			A = num,
			Iy = num2,
			Iz = num3,
			Imin = num4,
			I = Math.Sqrt(num4 / num),
			H = h,
			B = b,
			T = t,
			Ext = ext
		};
	}

	private static (double A, double Imax, double Imin) Dunwandig(List<((double x, double y) p, (double x, double y) q)> seg, double t)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		foreach (var item12 in seg)
		{
			(double, double) item = item12.p;
			(double x, double y) item2 = item12.q;
			double item3 = item.Item1;
			double item4 = item.Item2;
			double item5 = item2.x;
			double item6 = item2.y;
			double num4 = Math.Sqrt((item5 - item3) * (item5 - item3) + (item6 - item4) * (item6 - item4));
			num += num4 * t;
			num2 += num4 * t * (item3 + item5) / 2.0;
			num3 += num4 * t * (item4 + item6) / 2.0;
		}
		double num5 = num2 / num;
		double num6 = num3 / num;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		foreach (var item13 in seg)
		{
			(double, double) item = item13.p;
			(double x, double y) item7 = item13.q;
			double item8 = item.Item1;
			double item9 = item.Item2;
			double item10 = item7.x;
			double item11 = item7.y;
			double num10 = Math.Sqrt((item10 - item8) * (item10 - item8) + (item11 - item9) * (item11 - item9));
			double num11 = (item10 - item8) / num10;
			double num12 = (item11 - item9) / num10;
			double num13 = (item8 + item10) / 2.0 - num5;
			double num14 = (item9 + item11) / 2.0 - num6;
			double num15 = t * num10 * num10 * num10 / 12.0;
			double num16 = num10 * t * t * t / 12.0;
			double num17 = num10 * t;
			num7 += num15 * num12 * num12 + num16 * num11 * num11 + num17 * num14 * num14;
			num8 += num15 * num11 * num11 + num16 * num12 * num12 + num17 * num13 * num13;
			num9 += (num15 - num16) * num11 * num12 + num17 * num13 * num14;
		}
		double num18 = (num7 + num8) / 2.0;
		double num19 = Math.Sqrt((num7 - num8) * (num7 - num8) / 4.0 + num9 * num9);
		return (A: num, Imax: num18 + num19, Imin: num18 - num19);
	}

	private static double RhoPlooi(double c, double t, double fy, bool buiten)
	{
		double num = Math.Sqrt(235.0 / fy);
		double d = (buiten ? 0.43 : 4.0);
		double num2 = c / t / (28.4 * num * Math.Sqrt(d));
		if (buiten)
		{
			if (!(num2 <= 0.748))
			{
				return Math.Min(1.0, (num2 - 0.188) / (num2 * num2));
			}
			return 1.0;
		}
		if (!(num2 <= 0.673))
		{
			return Math.Min(1.0, (num2 - 0.22) / (num2 * num2));
		}
		return 1.0;
	}

	public static Profiel MaakPlaat(string vorm, double h, double b, double t, Materiaal mat)
	{
		double fy = mat.Fy;
		List<((double, double), (double, double))> source;
		string fam;
		bool flag;
		double strook;
		double num;
		string naam;
		switch (vorm)
		{
		case "koker":
			source = new List<((double, double), (double, double))>
			{
				((0.0, 0.0), (b - t, 0.0)),
				((b - t, 0.0), (b - t, h - t)),
				((b - t, h - t), (0.0, h - t)),
				((0.0, h - t), (0.0, 0.0))
			};
			fam = "Plaat koker (gesloten)";
			flag = true;
			strook = 2.0 * (h - t + (b - t));
			num = 2.0 * (1.0 - RhoPlooi(h - 3.0 * t, t, fy, buiten: false)) * (h - 3.0 * t) * t + 2.0 * (1.0 - RhoPlooi(b - 3.0 * t, t, fy, buiten: false)) * (b - 3.0 * t) * t;
			naam = $"{mat.Code} koker {G(h)}x{G(b)}x{G(t)}";
			break;
		case "U":
			source = new List<((double, double), (double, double))>
			{
				((b - t, 0.0), (0.0, 0.0)),
				((0.0, 0.0), (0.0, h - t)),
				((0.0, h - t), (b - t, h - t))
			};
			fam = "Plaat U (open)";
			flag = false;
			strook = h - t + 2.0 * (b - t);
			num = (1.0 - RhoPlooi(h - 2.0 * t, t, fy, buiten: false)) * (h - 2.0 * t) * t + 2.0 * (1.0 - RhoPlooi(b - t, t, fy, buiten: true)) * (b - t) * t;
			naam = $"{mat.Code} U {G(h)}x{G(b)}x{G(t)}";
			break;
		case "strip":
			source = new List<((double, double), (double, double))> { ((0.0, 0.0), (h, 0.0)) };
			fam = "Plaat strip (vlak)";
			flag = false;
			strook = h;
			num = 0.0;
			b = t;
			naam = $"{mat.Code} strip {G(h)}x{G(t)}";
			break;
		case "2L":
		{
			double num3 = 1.0;
			source = new List<((double, double), (double, double))>
			{
				((num3, h - t), (num3, 0.0)),
				((num3, 0.0), (num3 + h - t, 0.0)),
				((0.0 - num3, h - t), (0.0 - num3, 0.0)),
				((0.0 - num3, 0.0), (0.0 - num3 - (h - t), 0.0))
			};
			fam = "Plaat 2L (rug aan rug)";
			flag = false;
			strook = 2.0 * (h - t);
			num = 4.0 * (1.0 - RhoPlooi(h - t, t, fy, buiten: true)) * (h - t) * t;
			b = 2.0 * h + 2.0;
			naam = $"{mat.Code} 2L {G(h)}x{G(h)}x{G(t)}";
			break;
		}
		case "2U":
		{
			double num2 = 1.0;
			source = new List<((double, double), (double, double))>
			{
				((num2 + b - t, 0.0), (num2, 0.0)),
				((num2, 0.0), (num2, h - t)),
				((num2, h - t), (num2 + b - t, h - t)),
				((0.0 - num2 - (b - t), 0.0), (0.0 - num2, 0.0)),
				((0.0 - num2, 0.0), (0.0 - num2, h - t)),
				((0.0 - num2, h - t), (0.0 - num2 - (b - t), h - t))
			};
			fam = "Plaat 2U (rug aan rug)";
			flag = false;
			strook = h - t + 2.0 * (b - t);
			num = 2.0 * ((1.0 - RhoPlooi(h - 2.0 * t, t, fy, buiten: false)) * (h - 2.0 * t) * t + 2.0 * (1.0 - RhoPlooi(b - t, t, fy, buiten: true)) * (b - t) * t);
			naam = $"{mat.Code} 2U {G(h)}x{G(b)}x{G(t)}";
			b = 2.0 * b + 2.0;
			break;
		}
		default:
			source = new List<((double, double), (double, double))>
			{
				((0.0, h - t), (0.0, 0.0)),
				((0.0, 0.0), (h - t, 0.0))
			};
			fam = "Plaat hoek L (open)";
			flag = false;
			strook = 2.0 * (h - t);
			num = 2.0 * (1.0 - RhoPlooi(h - t, t, fy, buiten: true)) * (h - t) * t;
			b = h;
			naam = $"{mat.Code} hoek {G(h)}x{G(h)}x{G(t)}";
			break;
		}
		var (num4, iy, num5) = Dunwandig(source.Select((((double, double), (double, double)) s) => ((s.Item1.Item1, s.Item1.Item2), (s.Item2.Item1, s.Item2.Item2))).ToList(), t);
		return new Profiel
		{
			Naam = naam,
			Fam = fam,
			Vorm = vorm,
			A = num4,
			Iy = iy,
			Iz = num5,
			Imin = num5,
			I = Math.Sqrt(num5 / num4),
			H = h,
			B = b,
			T = t,
			Project = true,
			MatKey = mat.Naam,
			Strook = strook,
			Open = !flag,
			Aeff = Math.Max(num4 - num, 0.2 * num4),
			Pieces = ((!(vorm == "2L") && !(vorm == "2U")) ? 1 : 2)
		};
	}

	public static Profiel? Parse(string naam)
	{
		lock (_lock)
		{
			if (_custom.TryGetValue(naam, out Profiel value))
			{
				return value;
			}
			Match m = NameRx.Match(naam);
			if (!m.Success)
			{
				return null;
			}
			Materiaal materiaal = Materialen.Alle.FirstOrDefault((Materiaal x) => x.Project && x.Code == m.Groups["code"].Value);
			if (materiaal == null)
			{
				return null;
			}
			double[] array = (from s in m.Groups["d"].Value.Split('x')
				select double.Parse(s, CultureInfo.InvariantCulture)).ToArray();
			string value2 = m.Groups["shape"].Value;
			Profiel profiel;
			switch (value2)
			{
			case "strip":
				profiel = MaakPlaat("strip", array[0], array[0], array[^1], materiaal);
				break;
			case "hoek":
			case "2L":
				profiel = MaakPlaat(value2, array[0], array[0], array[^1], materiaal);
				break;
			default:
				profiel = ((array.Length != 3) ? null : MaakPlaat(value2, array[0], array[1], array[2], materiaal));
				break;
			}
			Profiel profiel2 = profiel;
			if (profiel2 == null)
			{
				return null;
			}
			_custom[naam] = profiel2;
			return profiel2;
		}
	}

	public static Profiel Maak(string vorm, double h, double b, double t, Materiaal mat)
	{
		Profiel profiel = MaakPlaat(vorm, h, b, t, mat);
		lock (_lock)
		{
			Profiel profiel2 = Zoek(profiel.Naam);
			if (profiel2 != null)
			{
				return profiel2;
			}
			_custom[profiel.Naam] = profiel;
			return profiel;
		}
	}

	private static List<Profiel> PlaatProfielen()
	{
		List<Profiel> list = new List<Profiel>();
		foreach (Materiaal item in Materialen.Alle.Where((Materiaal m) => m.Project))
		{
			double[] diktes = item.Diktes;
			foreach (double t in diktes)
			{
				(double, double)[] array = new (double, double)[9]
				{
					(15.0, 15.0),
					(20.0, 20.0),
					(25.0, 25.0),
					(30.0, 30.0),
					(40.0, 40.0),
					(50.0, 50.0),
					(20.0, 30.0),
					(25.0, 40.0),
					(30.0, 50.0)
				};
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					var (h, b) = array[num2];
					list.Add(MaakPlaat("koker", h, b, t, item));
				}
				array = new (double, double)[5]
				{
					(20.0, 15.0),
					(30.0, 20.0),
					(40.0, 25.0),
					(50.0, 30.0),
					(60.0, 30.0)
				};
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					var (h2, b2) = array[num2];
					list.Add(MaakPlaat("U", h2, b2, t, item));
				}
				double[] array2 = new double[5] { 15.0, 20.0, 25.0, 30.0, 40.0 };
				foreach (double num3 in array2)
				{
					list.Add(MaakPlaat("hoek", num3, num3, t, item));
				}
			}
		}
		return (from p in list
			where p.Strook <= 490.000000001
			orderby p.A
			select p).ToList();
	}

	private static List<Profiel> Bouw()
	{
		List<Profiel> profs = new List<Profiel>();
		(double, double)[] array = new (double, double)[12]
		{
			(26.9, 2.3),
			(33.7, 2.6),
			(42.4, 2.6),
			(48.3, 3.2),
			(60.3, 3.2),
			(76.1, 3.6),
			(88.9, 4.0),
			(101.6, 4.0),
			(114.3, 5.0),
			(139.7, 5.0),
			(168.3, 6.3),
			(219.1, 8.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (num, num2) = array[i];
			profs.Add(Standaard("CHS " + G(num) + "x" + G(num2), "CHS (ronde buis)", num, num, num2, ext: false));
		}
		array = new (double, double)[13]
		{
			(30.0, 3.0),
			(40.0, 3.0),
			(50.0, 3.0),
			(60.0, 3.0),
			(60.0, 4.0),
			(70.0, 4.0),
			(80.0, 4.0),
			(90.0, 5.0),
			(100.0, 5.0),
			(120.0, 5.0),
			(140.0, 6.0),
			(150.0, 8.0),
			(180.0, 8.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (num3, num4) = array[i];
			profs.Add(Standaard($"SHS {G(num3)}x{G(num3)}x{G(num4)}", "SHS (vierkante koker)", num3, num3, num4, ext: false));
		}
		(double, double, double)[] array2 = new (double, double, double)[8]
		{
			(50.0, 30.0, 3.0),
			(60.0, 40.0, 3.0),
			(80.0, 40.0, 4.0),
			(100.0, 50.0, 4.0),
			(120.0, 60.0, 5.0),
			(140.0, 80.0, 5.0),
			(160.0, 80.0, 6.0),
			(200.0, 100.0, 6.0)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (num5, num6, num7) = array2[i];
			profs.Add(Standaard($"RHS {G(num5)}x{G(num6)}x{G(num7)}", "RHS (rechth. koker)", num5, num6, num7, ext: false));
		}
		profs = profs.OrderBy((Profiel p) => p.A).ToList();
		HashSet<string> namen = new HashSet<string>(profs.Select((Profiel p) => p.Naam));
		double[] array3 = new double[13]
		{
			21.3, 26.9, 33.7, 42.4, 48.3, 60.3, 76.1, 88.9, 101.6, 114.3,
			139.7, 168.3, 219.1
		};
		foreach (double num8 in array3)
		{
			double[] array4 = new double[9] { 1.5, 2.0, 2.6, 3.2, 4.0, 5.0, 6.3, 8.0, 10.0 };
			foreach (double num10 in array4)
			{
				if ((num8 / 30.0 <= num10 && num10 <= num8 / 6.0) || (num10 == 1.5 && num8 <= 60.3))
				{
					Ext("CHS " + G(num8) + "x" + G(num10), "CHS (ronde buis)", num8, num8, num10);
				}
			}
		}
		array3 = new double[16]
		{
			20.0, 25.0, 30.0, 40.0, 50.0, 60.0, 70.0, 80.0, 90.0, 100.0,
			120.0, 140.0, 150.0, 160.0, 180.0, 200.0
		};
		foreach (double num11 in array3)
		{
			double[] array4 = new double[9] { 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0 };
			foreach (double num12 in array4)
			{
				if (num11 / 50.0 <= num12 && num12 <= num11 / 6.0)
				{
					Ext($"SHS {G(num11)}x{G(num11)}x{G(num12)}", "SHS (vierkante koker)", num11, num11, num12);
				}
			}
		}
		array = new (double, double)[12]
		{
			(40.0, 20.0),
			(50.0, 30.0),
			(60.0, 40.0),
			(80.0, 40.0),
			(100.0, 50.0),
			(100.0, 60.0),
			(120.0, 60.0),
			(120.0, 80.0),
			(140.0, 80.0),
			(150.0, 100.0),
			(160.0, 80.0),
			(200.0, 100.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(double, double) tuple4 = array[i];
			double item = tuple4.Item1;
			double item2 = tuple4.Item2;
			array3 = new double[8] { 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 6.0, 8.0 };
			foreach (double num13 in array3)
			{
				if (item / 50.0 <= num13 && num13 <= item2 / 5.0)
				{
					Ext($"RHS {G(item)}x{G(item2)}x{G(num13)}", "RHS (rechth. koker)", item, item2, num13);
				}
			}
		}
		profs.AddRange(PlaatProfielen());
		return profs.OrderBy((Profiel p) => Templates.PyRound(p.A, 6)).ThenBy((Profiel p) => p.Naam, StringComparer.Ordinal).ToList();
		void Ext(string naam, string fam, double h, double b, double t)
		{
			if (namen.Add(naam))
			{
				profs.Add(Standaard(naam, fam, h, b, t, ext: true));
			}
		}
	}

	public static Profiel? Zoek(string? naam)
	{
		if (naam == null)
		{
			return null;
		}
		if (_opNaam == null)
		{
			_opNaam = (from p in Alle
				group p by p.Naam).ToDictionary((IGrouping<string, Profiel> g) => g.Key, (IGrouping<string, Profiel> g) => g.First());
		}
		if (!_opNaam.TryGetValue(naam, out Profiel value))
		{
			return Parse(naam);
		}
		return value;
	}
}
