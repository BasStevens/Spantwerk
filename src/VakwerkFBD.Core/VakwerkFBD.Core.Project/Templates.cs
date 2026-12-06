using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Project;

public static class Templates
{
	private const double G = 9.81;

	public static Truss Warren(double span = 12.0, double hoogte = 2.0, int velden = 4, double q = 10.0)
	{
		Truss truss = new Truss
		{
			Title = $"Warren truss {span:0.##} m"
		};
		double num = span / (double)velden;
		for (int i = 0; i <= velden; i++)
		{
			truss.AddNode($"O{i + 1}", (double)i * num, 0.0);
		}
		for (int j = 0; j < velden; j++)
		{
			truss.AddNode($"B{j + 1}", ((double)j + 0.5) * num, hoogte);
		}
		for (int k = 0; k < velden; k++)
		{
			truss.AddMember($"O{k + 1}", $"O{k + 2}");
		}
		for (int l = 0; l < velden - 1; l++)
		{
			truss.AddMember($"B{l + 1}", $"B{l + 2}");
		}
		for (int m = 0; m < velden; m++)
		{
			truss.AddMember($"O{m + 1}", $"B{m + 1}");
			truss.AddMember($"B{m + 1}", $"O{m + 2}");
		}
		truss.AddSupport("O1", "scharnier");
		truss.AddSupport($"O{velden + 1}", "rol-horizontaal");
		for (int n = 0; n < velden; n++)
		{
			truss.AddLoad($"B{n + 1}", 0.0, 0.0 - q);
		}
		return truss;
	}

	public static Truss Pratt(double span = 12.0, double hoogte = 2.0, int velden = 4, double q = 10.0)
	{
		Truss truss = new Truss
		{
			Title = $"Pratt truss {span:0.##} m"
		};
		double num = span / (double)velden;
		for (int i = 0; i <= velden; i++)
		{
			truss.AddNode($"O{i + 1}", (double)i * num, 0.0);
			truss.AddNode($"B{i + 1}", (double)i * num, hoogte);
		}
		for (int j = 0; j < velden; j++)
		{
			truss.AddMember($"O{j + 1}", $"O{j + 2}");
			truss.AddMember($"B{j + 1}", $"B{j + 2}");
		}
		for (int k = 0; k <= velden; k++)
		{
			truss.AddMember($"O{k + 1}", $"B{k + 1}");
		}
		double num2 = (double)velden / 2.0;
		for (int l = 0; l < velden; l++)
		{
			if ((double)l < num2)
			{
				truss.AddMember($"B{l + 1}", $"O{l + 2}");
			}
			else
			{
				truss.AddMember($"O{l + 1}", $"B{l + 2}");
			}
		}
		truss.AddSupport("O1", "scharnier");
		truss.AddSupport($"O{velden + 1}", "rol-horizontaal");
		for (int m = 1; m < velden; m++)
		{
			truss.AddLoad($"B{m + 1}", 0.0, 0.0 - q);
		}
		return truss;
	}

	public static Truss Howe(double span = 12.0, double hoogte = 2.0, int velden = 4, double q = 10.0)
	{
		Truss t = Pratt(span, hoogte, velden, q);
		t.Title = $"Howe truss {span:0.##} m";
		foreach (Member item in t.Members.Where((Member m) => Math.Abs(t.P(m.A).X - t.P(m.B).X) > 1E-09 && Math.Abs(t.P(m.A).Y - t.P(m.B).Y) > 1E-09).ToList())
		{
			t.RemoveMember(item);
		}
		double num = (double)velden / 2.0;
		for (int num2 = 0; num2 < velden; num2++)
		{
			if ((double)num2 < num)
			{
				t.AddMember($"O{num2 + 1}", $"B{num2 + 2}");
			}
			else
			{
				t.AddMember($"B{num2 + 1}", $"O{num2 + 2}");
			}
		}
		return t;
	}

	public static Truss KuboPortaal(double pallet = 1.2, double span = 1.0, double hOnder = 1.07, double hTop = 1.2, int velden = 2, double massa = 70.0, int benen = 3)
	{
		Truss truss = new Truss
		{
			Title = $"KUBO roof truss {span * 1000.0:0} mm"
		};
		double num = (pallet - span) / 2.0;
		double num2 = num + span;
		double num3 = pallet / 2.0;
		int num4 = Math.Max(1, velden);
		List<double> list = new List<double>();
		for (int i = 0; i <= num4; i++)
		{
			list.Add(num + (num3 - 0.125 - num) * (double)i / (double)num4);
		}
		for (int j = 0; j <= num4; j++)
		{
			list.Add(num3 + 0.125 + (num2 - num3 - 0.125) * (double)j / (double)num4);
		}
		int num5 = list.Count - 1;
		for (int k = 0; k < list.Count; k++)
		{
			truss.AddNode($"B{k}", list[k], hOnder);
			truss.AddNode($"T{k}", list[k], hTop);
		}
		for (int l = 0; l < num5; l++)
		{
			truss.AddMember($"B{l}", $"B{l + 1}");
			truss.AddMember($"T{l}", $"T{l + 1}");
		}
		for (int m = 0; m <= num5; m++)
		{
			truss.AddMember($"B{m}", $"T{m}");
		}
		int num6 = num5 / 2;
		for (int n = 0; n < num5; n++)
		{
			if (n < num6)
			{
				truss.AddMember($"T{n}", $"B{n + 1}");
			}
			else
			{
				truss.AddMember($"B{n}", $"T{n + 1}");
			}
		}
		truss.AddNode("V1", num, 0.0);
		truss.AddNode("V2", num2, 0.0);
		truss.AddMember("V1", "B0");
		truss.AddMember("V2", $"B{num5}");
		truss.AddSupport("V1", "scharnier");
		truss.AddSupport("V2", "scharnier");
		truss.AddNode("V3", 0.0, 0.0);
		truss.AddMember("V3", "B0");
		truss.AddSupport("V3", "scharnier");
		if (benen >= 4)
		{
			truss.AddNode("V4", pallet, 0.0);
			truss.AddMember("V4", $"B{num5}");
			truss.AddSupport("V4", "scharnier");
		}
		double num7 = massa * 9.81 / 1000.0 / 2.0;
		truss.AddLoad($"B{num6}", 0.0, 0.0 - num7);
		truss.AddLoad($"B{num6 + 1}", 0.0, 0.0 - num7);
		return truss;
	}

	public static Truss OctatubeDak(double pallet = 1.2, double xLinks = 0.1, double xSteun = 0.875, double xTip = 1.15, double hOnder = 0.75, double hTop = 1.1, int velden = 3, double massa = 70.0)
	{
		Truss truss = new Truss
		{
			Title = $"Octatube roof {xTip * 1000.0:0} mm, cantilever"
		};
		int num = Math.Max(1, velden);
		List<double> list = new List<double>();
		for (int i = 0; i <= num; i++)
		{
			list.Add(xLinks + (xSteun - xLinks) * (double)i / (double)num);
		}
		list.Add(xTip);
		int num2 = list.Count - 1;
		for (int j = 0; j < list.Count; j++)
		{
			truss.AddNode($"B{j}", list[j], hOnder);
			truss.AddNode($"T{j}", list[j], hTop);
		}
		for (int k = 0; k < num2; k++)
		{
			truss.AddMember($"B{k}", $"B{k + 1}");
			truss.AddMember($"T{k}", $"T{k + 1}");
		}
		for (int l = 0; l <= num2; l++)
		{
			truss.AddMember($"B{l}", $"T{l}");
		}
		for (int m = 0; m < num2; m++)
		{
			if (m % 2 == 0 && m != num2 - 1)
			{
				truss.AddMember($"B{m}", $"T{m + 1}");
			}
			else
			{
				truss.AddMember($"T{m}", $"B{m + 1}");
			}
		}
		truss.AddNode("V1", xLinks, 0.0);
		truss.AddNode("V3", 0.0, 0.0);
		truss.AddNode("V2", xSteun, 0.0);
		truss.AddMember("V1", "B0");
		truss.AddMember("V3", "B0");
		truss.AddMember("V2", $"B{num}");
		string[] array = new string[3] { "V1", "V2", "V3" };
		foreach (string name in array)
		{
			truss.AddSupport(name, "scharnier");
		}
		truss.AddLoad($"B{num2}", 0.0, (0.0 - massa) * 9.81 / 1000.0);
		return truss;
	}

	public static Truss MammoetKraan(double basis = 0.25, double hoogte = 0.7, double reikwijdte = 0.5, double jibHoogte = 0.15, int veldenToren = 3, int veldenJib = 3, double massa = 70.0)
	{
		Truss truss = new Truss
		{
			Title = $"Mammoet quay crane {reikwijdte * 1000.0:0} mm reach"
		};
		int num = Math.Max(1, veldenToren);
		for (int i = 0; i <= num; i++)
		{
			double y = hoogte * (double)i / (double)num;
			truss.AddNode($"L{i}", 0.0, y);
			truss.AddNode($"R{i}", basis, y);
		}
		for (int j = 0; j < num; j++)
		{
			truss.AddMember($"L{j}", $"L{j + 1}");
			truss.AddMember($"R{j}", $"R{j + 1}");
			truss.AddMember($"L{j}", $"R{j}");
			if (j % 2 == 0)
			{
				truss.AddMember($"L{j}", $"R{j + 1}");
			}
			else
			{
				truss.AddMember($"R{j}", $"L{j + 1}");
			}
		}
		truss.AddMember($"L{num}", $"R{num}");
		int num2 = Math.Max(1, veldenJib);
		truss.AddNode("U0", 0.0, hoogte + jibHoogte);
		truss.AddNode("U1", basis, hoogte + jibHoogte);
		truss.AddMember($"L{num}", "U0");
		truss.AddMember($"R{num}", "U1");
		truss.AddMember("U0", "U1");
		truss.AddMember($"L{num}", "U1");
		string a = $"R{num}";
		string a2 = "U1";
		for (int k = 0; k < num2; k++)
		{
			double x = basis + reikwijdte * (double)(k + 1) / (double)num2;
			string text = $"J{k + 1}";
			string text2 = $"W{k + 1}";
			truss.AddNode(text, x, hoogte);
			truss.AddNode(text2, x, hoogte + jibHoogte);
			truss.AddMember(a, text);
			truss.AddMember(a2, text2);
			truss.AddMember(text, text2);
			if (k % 2 == 0)
			{
				truss.AddMember(a2, text);
			}
			else
			{
				truss.AddMember(a, text2);
			}
			a = text;
			a2 = text2;
		}
		truss.AddSupport("L0", "scharnier");
		truss.AddSupport("R0", "rol-horizontaal");
		truss.AddLoad($"J{num2}", 0.0, (0.0 - massa) * 9.81 / 1000.0);
		return truss;
	}

	public static double PyRound(double x, int nd)
	{
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		return (double)Math.Round(decimal.Parse(x.ToString("G17", invariantCulture), NumberStyles.Float, invariantCulture), nd, MidpointRounding.ToEven);
	}

	public static double[] Reeks(double a, double b, int n, int nd = 3)
	{
		if (n <= 1 || Math.Abs(b - a) < 1E-12)
		{
			return new double[1] { PyRound(a, nd) };
		}
		return (from v in (from i in Enumerable.Range(0, n)
				select PyRound(a + (b - a) * (double)i / (double)(n - 1), nd)).Distinct()
			orderby v
			select v).ToArray();
	}

	private static double[] Plus(double basis, IEnumerable<double> d)
	{
		return (from v in d.Select((double x) => PyRound(basis + x, 3)).Distinct()
			orderby v
			select v).ToArray();
	}

	public static List<Family> ProjectFamilies(Requirements e, int grondig = 2)
	{
		int num = grondig switch
		{
			1 => 3, 
			3 => 6, 
			_ => 4, 
		};
		double P = e.Pallet.Breedte;
		double yMax = e.Bouwruimte.YMax;
		double m = e.Massa;
		LoadPoint lp = e.Lastpunt;
		List<Family> list = new List<Family>();
		switch (e.Project)
		{
		case "KUBO":
		{
			FreeSpace freeSpace = e.VrijeRuimtes[0];
			CircleSpace circleSpace = ((e.Cirkels.Count > 0) ? e.Cirkels[0] : new CircleSpace
			{
				X = P / 2.0,
				Y = 0.93,
				D = 0.25
			});
			double num3 = circleSpace.Y + circleSpace.D / 2.0;
			list.Add(new Family("KUBO-portaal met tralie", new List<(string, double[])>
			{
				("span", Reeks(Math.Max(freeSpace.X1 - freeSpace.X0 + 0.01, P - 0.48), P - 0.04, num + 1)),
				("h_onder", Plus(num3, new double[5] { 0.006, 0.02, 0.04, 0.07, 0.1 }.Take(num + 1))),
				("dh", Reeks(0.06, Math.Max(0.07, yMax - num3 - 0.01), num)),
				("velden", new double[4] { 1.0, 2.0, 3.0, 4.0 }.Take(Math.Max(2, num)).ToArray()),
				("benen", new double[2] { 3.0, 4.0 })
			}, (IReadOnlyDictionary<string, double> p) =>
			{
				if (p["h_onder"] + p["dh"] > yMax + 1E-09)
				{
					throw new InvalidOperationException("higher than the build space");
				}
				return KuboPortaal(P, p["span"], p["h_onder"], p["h_onder"] + p["dh"], (int)p["velden"], m, (int)p["benen"]);
			}));
			break;
		}
		case "Octatube":
		{
			List<BasePlate> list2 = e.Grondplaten.OrderBy((BasePlate g) => g.X0).ToList();
			double num2 = e.VrijeRuimtes.Max((FreeSpace r) => r.Y1);
			List<(string, double[])> list3 = new List<(string, double[])> { ("x_links", Reeks(0.03, Math.Max(0.035, list2[0].X1 - 0.01), num)) };
			list3.Add(("x_steun", Reeks(list2[list2.Count - 1].X0 + 0.006, list2[list2.Count - 1].X1 - 0.006, Math.Max(2, num - 1))));
			list3.Add(("h_onder", Plus(num2, new double[6] { 0.01, 0.03, 0.06, 0.1, 0.15, 0.2 }.Take(num + 1))));
			list3.Add(("dh", Reeks(0.08, Math.Max(0.09, yMax - num2 - 0.02), num + 1)));
			list3.Add(("velden", new double[4] { 2.0, 3.0, 4.0, 5.0 }.Take(Math.Max(2, num)).ToArray()));
			list.Add(new Family("Dak met overhang (tralie)", list3, (IReadOnlyDictionary<string, double> p) =>
			{
				if (p["h_onder"] + p["dh"] > yMax + 1E-09)
				{
					throw new InvalidOperationException("higher than the build space");
				}
				return OctatubeDak(P, p["x_links"], p["x_steun"], lp.X, p["h_onder"], p["h_onder"] + p["dh"], (int)p["velden"], m);
			}));
			break;
		}
		case "Mammoet":
		{
			BasePlate gp = e.Grondplaten[0];
			double basis = gp.X1 - gp.X0;
			list.Add(new Family("Kraan: toren met uitlegger", new List<(string, double[])>
			{
				("hoogte", Reeks(lp.YMin + 0.02, Math.Max(lp.YMin + 0.03, yMax - 0.1), num + 1)),
				("jib_hoogte", Reeks(0.08, 0.3, num + 1)),
				("velden_toren", new double[4] { 2.0, 3.0, 4.0, 5.0 }.Take(Math.Max(2, num)).ToArray()),
				("velden_jib", new double[4] { 2.0, 3.0, 4.0, 5.0 }.Take(Math.Max(2, num)).ToArray())
			}, (IReadOnlyDictionary<string, double> p) =>
			{
				if (p["hoogte"] + p["jib_hoogte"] > yMax + 1E-09)
				{
					throw new InvalidOperationException("higher than the build space");
				}
				Truss truss = MammoetKraan(basis, p["hoogte"], lp.X - gp.X1, p["jib_hoogte"], (int)p["velden_toren"], (int)p["velden_jib"], m);
				if (gp.X0 != 0.0)
				{
					foreach (KeyValuePair<string, Vec3> item in truss.Nodes.ToList())
					{
						truss.MoveNode(item.Key, item.Value + new Vec3(gp.X0, 0.0, 0.0));
					}
				}
				return truss;
			}));
			break;
		}
		}
		return list;
	}

	public static IEnumerable<Dictionary<string, double>> Combinations(IReadOnlyList<(string Param, double[] Values)> space)
	{
		int[] idx = new int[space.Count];
		if (space.Any(((string Param, double[] Values) s) => s.Values.Length == 0))
		{
			yield break;
		}
		int num2;
		do
		{
			Dictionary<string, double> dictionary = new Dictionary<string, double>();
			for (int num = 0; num < space.Count; num++)
			{
				dictionary[space[num].Param] = space[num].Values[idx[num]];
			}
			yield return dictionary;
			for (num2 = space.Count - 1; num2 >= 0; num2--)
			{
				idx[num2]++;
				if (idx[num2] < space[num2].Values.Length)
				{
					break;
				}
				idx[num2] = 0;
			}
		}
		while (num2 >= 0);
	}

	public static Truss Project(Requirements e)
	{
		Truss truss = null;
		List<Family> list = ProjectFamilies(e);
		if (list.Count > 0)
		{
			Family family = list[0];
			Dictionary<string, double> dictionary = family.Space.ToDictionary(((string Param, double[] Values) s) => s.Param, ((string Param, double[] Values) s) => s.Values[s.Values.Length / 2]);
			foreach (Dictionary<string, double> item in new Dictionary<string, double>[1] { dictionary }.Concat(Combinations(family.Space)))
			{
				Truss truss2;
				try
				{
					truss2 = family.Build(item);
				}
				catch (InvalidOperationException)
				{
					continue;
				}
				if (e.GeometryOk(truss2))
				{
					truss = truss2;
					break;
				}
			}
		}
		if (truss == null)
		{
			truss = new Truss();
		}
		truss.Eisen = e.Clone();
		truss.Title = e.Titel + " (template with requirements)";
		return truss;
	}

	public static Truss Project(string naam)
	{
		return Project(Requirements.Default(naam));
	}
}
