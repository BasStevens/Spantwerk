using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public static class DesignGenerator
{
	public record Layout(string Pattern, string Shape, string Description, Truss Model);

	public static readonly string[] Patterns = new string[5] { "Pratt", "Howe", "Warren", "Warren + verticals", "X-braced" };

	private const double G = 9.81;

	private static void Web(Truss t, IReadOnlyList<string> bot, IReadOnlyList<string> top, string pattern, int mid, int firstVertical = 0)
	{
		int num = bot.Count - 1;
		bool flag;
		switch (pattern)
		{
		case "Pratt":
		case "Howe":
		case "Warren + verticals":
		case "X-braced":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = flag;
		for (int i = firstVertical; i <= num; i++)
		{
			if (flag2 || i == 0 || i == num)
			{
				t.AddMember(bot[i], top[i]);
			}
		}
		for (int j = 0; j < num; j++)
		{
			switch (pattern)
			{
			case "Pratt":
				if (j < mid)
				{
					t.AddMember(top[j], bot[j + 1]);
				}
				else
				{
					t.AddMember(bot[j], top[j + 1]);
				}
				break;
			case "Howe":
				if (j < mid)
				{
					t.AddMember(bot[j], top[j + 1]);
				}
				else
				{
					t.AddMember(top[j], bot[j + 1]);
				}
				break;
			case "X-braced":
				t.AddMember(top[j], bot[j + 1]);
				t.AddMember(bot[j], top[j + 1]);
				break;
			default:
				if (j % 2 == 0)
				{
					t.AddMember(bot[j], top[j + 1]);
				}
				else
				{
					t.AddMember(top[j], bot[j + 1]);
				}
				break;
			}
		}
	}

	private static double ShapeFactor(string shape, double s)
	{
		s = Math.Clamp(s, 0.0, 1.0);
		return shape switch
		{
			"gable" => 0.4 + 0.6 * s, 
			"arch" => 0.4 + 0.6 * Math.Sqrt(1.0 - (1.0 - s) * (1.0 - s)), 
			"tapered" => 0.4 + 0.6 * s, 
			_ => 1.0, 
		};
	}

	public static Truss Kubo(Requirements e, string pattern, string shape, double span, double hOnder, double dh, int velden, int benen)
	{
		double breedte = e.Pallet.Breedte;
		double massa = e.Massa;
		Truss truss = new Truss();
		double num = (breedte - span) / 2.0;
		double num2 = num + span;
		double num3 = breedte / 2.0;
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
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		for (int k = 0; k <= num5; k++)
		{
			double s = 1.0 - Math.Abs(list[k] - num3) / Math.Max(num3 - num, 1E-09);
			truss.AddNode($"B{k}", list[k], hOnder);
			truss.AddNode($"T{k}", list[k], hOnder + dh * ShapeFactor(shape, s));
			list2.Add($"B{k}");
			list3.Add($"T{k}");
		}
		for (int l = 0; l < num5; l++)
		{
			truss.AddMember(list2[l], list2[l + 1]);
			truss.AddMember(list3[l], list3[l + 1]);
		}
		Web(truss, list2, list3, pattern, num4);
		truss.AddMember(list2[num4], list3[num4]);
		truss.AddMember(list2[num4 + 1], list3[num4 + 1]);
		truss.AddNode("V1", num, 0.0);
		truss.AddNode("V2", num2, 0.0);
		truss.AddNode("V3", 0.0, 0.0);
		truss.AddMember("V1", "B0");
		truss.AddMember("V2", $"B{num5}");
		truss.AddMember("V3", "B0");
		string[] array = new string[3] { "V1", "V2", "V3" };
		foreach (string name in array)
		{
			truss.AddSupport(name, "scharnier");
		}
		if (benen >= 4)
		{
			truss.AddNode("V4", breedte, 0.0);
			truss.AddMember("V4", $"B{num5}");
			truss.AddSupport("V4", "scharnier");
		}
		double num6 = massa * 9.81 / 1000.0 / 2.0;
		truss.AddLoad($"B{num4}", 0.0, 0.0 - num6);
		truss.AddLoad($"B{num4 + 1}", 0.0, 0.0 - num6);
		return truss;
	}

	public static Truss Octatube(Requirements e, string pattern, string shape, double xLinks, double xSteun, double hOnder, double dh, int velden)
	{
		Truss truss = new Truss();
		double x = e.Lastpunt.X;
		int num = Math.Max(1, velden);
		List<double> list = new List<double>();
		for (int i = 0; i <= num; i++)
		{
			list.Add(xLinks + (xSteun - xLinks) * (double)i / (double)num);
		}
		list.Add(x);
		int num2 = list.Count - 1;
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		for (int j = 0; j <= num2; j++)
		{
			double s = ((list[j] <= xSteun) ? (0.5 + 0.5 * (list[j] - xLinks) / Math.Max(xSteun - xLinks, 1E-09)) : 0.0);
			truss.AddNode($"B{j}", list[j], hOnder);
			truss.AddNode($"T{j}", list[j], hOnder + dh * ((shape == "flat") ? 1.0 : ShapeFactor("tapered", s)));
			list2.Add($"B{j}");
			list3.Add($"T{j}");
		}
		for (int k = 0; k < num2; k++)
		{
			truss.AddMember(list2[k], list2[k + 1]);
			truss.AddMember(list3[k], list3[k + 1]);
		}
		Web(truss, list2, list3, pattern, (!(pattern == "Howe")) ? num2 : 0);
		truss.AddMember(list2[num], list3[num]);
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
		truss.AddLoad($"B{num2}", 0.0, (0.0 - e.Massa) * 9.81 / 1000.0);
		return truss;
	}

	public static Truss Mammoet(Requirements e, string pattern, string shape, double hoogte, double jibH, int veldenToren, int veldenJib)
	{
		BasePlate basePlate = e.Grondplaten[0];
		double num = basePlate.X1 - basePlate.X0;
		double num2 = e.Lastpunt.X - basePlate.X1;
		Truss truss = new Truss();
		int num3 = Math.Max(1, veldenToren);
		for (int i = 0; i <= num3; i++)
		{
			double y = hoogte * (double)i / (double)num3;
			truss.AddNode($"L{i}", 0.0, y);
			truss.AddNode($"R{i}", num, y);
		}
		for (int j = 0; j < num3; j++)
		{
			truss.AddMember($"L{j}", $"L{j + 1}");
			truss.AddMember($"R{j}", $"R{j + 1}");
			truss.AddMember($"L{j}", $"R{j}");
			bool flag = ((pattern == "Warren" || pattern == "Warren + verticals") ? true : false);
			bool flag2 = flag;
			if (pattern == "X-braced")
			{
				truss.AddMember($"L{j}", $"R{j + 1}");
				truss.AddMember($"R{j}", $"L{j + 1}");
			}
			else if (!flag2 || j % 2 == 0)
			{
				truss.AddMember($"L{j}", $"R{j + 1}");
			}
			else
			{
				truss.AddMember($"R{j}", $"L{j + 1}");
			}
		}
		truss.AddMember($"L{num3}", $"R{num3}");
		truss.AddNode("U0", 0.0, hoogte + jibH);
		truss.AddNode("U1", num, hoogte + jibH);
		truss.AddMember($"L{num3}", "U0");
		truss.AddMember($"R{num3}", "U1");
		truss.AddMember("U0", "U1");
		truss.AddMember($"L{num3}", "U1");
		int num4 = Math.Max(1, veldenJib);
		List<string> list = new List<string> { $"R{num3}" };
		List<string> list2 = new List<string> { "U1" };
		for (int k = 1; k <= num4; k++)
		{
			double x = num + num2 * (double)k / (double)num4;
			double s = 1.0 - (double)k / (double)num4;
			truss.AddNode($"J{k}", x, hoogte);
			truss.AddNode($"W{k}", x, hoogte + jibH * ((shape == "flat") ? 1.0 : ShapeFactor("tapered", s)));
			list.Add($"J{k}");
			list2.Add($"W{k}");
		}
		for (int l = 0; l < num4; l++)
		{
			truss.AddMember(list[l], list[l + 1]);
			truss.AddMember(list2[l], list2[l + 1]);
		}
		Web(truss, list, list2, pattern, (!(pattern == "Howe")) ? num4 : 0, 1);
		truss.AddMember(list[num4], list2[num4]);
		truss.AddSupport("L0", "scharnier");
		truss.AddSupport("R0", "rol-horizontaal");
		truss.AddLoad($"J{num4}", 0.0, (0.0 - e.Massa) * 9.81 / 1000.0);
		if (basePlate.X0 != 0.0)
		{
			foreach (KeyValuePair<string, Vec3> item in truss.Nodes.ToList())
			{
				truss.MoveNode(item.Key, item.Value + new Vec3(basePlate.X0, 0.0, 0.0));
			}
		}
		return truss;
	}

	public static double[] PlaneSpacings(int level)
	{
		return level switch
		{
			1 => new double[1] { 0.25 }, 
			2 => new double[2] { 0.2, 0.25 }, 
			_ => new double[3] { 0.15, 0.2, 0.25 }, 
		};
	}

	public static Truss To3D(Truss t2, double spacing, int planes = 2)
	{
		var (t3, _) = Spanten3D.Maak(t2, planes, Enumerable.Repeat(spacing, planes - 1).ToList(), verband: false);
		foreach (string item in t3.SupportsByNode.Keys.ToList())
		{
			t3.SupportsByNode[item] = "kogel";
		}
		foreach (string item2 in t3.Loads.Keys.ToList())
		{
			t3.Loads[item2] = t3.Loads[item2] * (1.0 / (double)planes);
		}
		double y = (t2.Eisen?.Pallet.Diepte ?? 0.8) / 2.0 - spacing * (double)(planes - 1) / 2.0;
		foreach (KeyValuePair<string, Vec3> item3 in t3.Nodes.ToList())
		{
			t3.MoveNode(item3.Key, item3.Value + new Vec3(0.0, y, 0.0));
		}
		t3.Eisen = t2.Eisen?.Clone();
		List<(string, string, string)> list = new List<(string, string, string)>();
		for (int i = 0; i + 1 < planes; i++)
		{
			foreach (string item4 in from n in t2.NodeNames
				where !t2.SupportsByNode.ContainsKey(n)
				orderby t2.P(n).Y descending, t2.P(n).X
				select n)
			{
				list.Add(("gording", N(item4, i), N(item4, i + 1)));
			}
			foreach (Member item5 in from m in t2.Members
				orderby Math.Min(t2.P(m.A).Y, t2.P(m.B).Y) descending, t2.Length(m)
				select m)
			{
				list.Add(("verband", N(item5.A, i), N(item5.B, i + 1)));
				list.Add(("verband", N(item5.B, i), N(item5.A, i + 1)));
			}
		}
		list = list.Where(((string soort, string a, string b) c) => t3.HasNode(c.a) && t3.HasNode(c.b) && AutoMembers.Allowed(t3, c.a, c.b)).ToList();
		Spanten3D.VulAanTotBepaald(t3, list);
		return t3;
		static string N(string n, int k)
		{
			if (k != 0)
			{
				return $"{n}_{k}";
			}
			return n;
		}
	}

	public static bool Fits3D(Truss t)
	{
		if (t.Dim == 3)
		{
			Requirements e = t.Eisen;
			if (e != null)
			{
				double yc = e.Pallet.Diepte / 2.0;
				if (t.Nodes.Any((KeyValuePair<string, Vec3> kv) => kv.Value.Y < -1E-06 || kv.Value.Y > e.Pallet.Diepte + 1E-06))
				{
					return false;
				}
				return t.SupportsByNode.Keys.All((string n) => Math.Abs(t.P(n).Y - yc) <= 0.125001);
			}
		}
		return true;
	}

	private static double[] Plus(double b, IEnumerable<double> d)
	{
		return (from v in d.Select((double x) => Templates.PyRound(b + x, 3)).Distinct()
			orderby v
			select v).ToArray();
	}

	public static List<Layout> Layouts(Requirements e, int level, bool threeD)
	{
		List<Layout> list = Layouts(e, level);
		if (!threeD)
		{
			return list;
		}
		double[] spacings = PlaneSpacings(level);
		return (from x in list.AsParallel().AsOrdered().SelectMany((Layout l) => spacings.Select((double d) =>
			{
				Truss truss;
				try
				{
					truss = To3D(l.Model, d);
				}
				catch (ArgumentException)
				{
					return (Layout)null;
				}
				if (truss.GetDeterminacy().Degree < 0 || !Fits3D(truss) || !e.GeometryOk(truss))
				{
					return (Layout)null;
				}
				string text = $"{l.Description}, 2 planes {d * 1000.0:0} apart";
				truss.Title = $"{e.Project} 3D: {l.Pattern}, {l.Shape}, {text}";
				return new Layout(l.Pattern, l.Shape, text, truss);
			}))
			where (object)x != null
			select (x)).ToList();
	}

	public static List<Layout> Layouts(Requirements e, int level)
	{
		int num = Math.Clamp(level, 1, 3) + 1;
		double breedte = e.Pallet.Breedte;
		double yMax = e.Bouwruimte.YMax;
		List<Layout> uit = new List<Layout>();
		switch (e.Project)
		{
		case "KUBO":
		{
			FreeSpace freeSpace = e.VrijeRuimtes[0];
			CircleSpace circleSpace = ((e.Cirkels.Count > 0) ? e.Cirkels[0] : new CircleSpace
			{
				X = breedte / 2.0,
				Y = 0.93,
				D = 0.25
			});
			double num2 = circleSpace.Y + circleSpace.D / 2.0;
			double[] array6 = Templates.Reeks(Math.Max(freeSpace.X1 - freeSpace.X0 + 0.01, breedte - 0.48), breedte - 0.04, num);
			double[] array7 = Plus(num2, new double[4] { 0.006, 0.03, 0.06, 0.09 }.Take(num));
			double[] array8 = Templates.Reeks(0.06, Math.Max(0.07, yMax - num2 - 0.02), num);
			IEnumerable<int> enumerable3 = new int[4] { 1, 2, 3, 4 }.Take(num);
			int[] array9 = ((level < 3) ? new int[1] { 3 } : new int[2] { 3, 4 });
			string[] patterns = Patterns;
			foreach (string pat2 in patterns)
			{
				string[] array3 = new string[3] { "flat", "gable", "arch" };
				foreach (string shape2 in array3)
				{
					double[] array4 = array6;
					foreach (double sp in array4)
					{
						double[] array5 = array7;
						foreach (double h2 in array5)
						{
							double[] array10 = array8;
							foreach (double dh in array10)
							{
								foreach (int v in enumerable3)
								{
									int[] array11 = array9;
									foreach (int b2 in array11)
									{
										Voeg(pat2, shape2, $"span {Mm(sp)}, bottom {Mm(h2)}, depth {Mm(dh)}, {v}+{v} panels{((b2 == 4) ? ", 4 legs" : "")}", () =>
										{
											if (h2 + dh > yMax + 1E-09)
											{
												throw new InvalidOperationException();
											}
											return Kubo(e, pat2, shape2, sp, h2, dh, v, b2);
										});
									}
								}
							}
						}
					}
				}
			}
			break;
		}
		case "Octatube":
		{
			List<BasePlate> list = e.Grondplaten.OrderBy((BasePlate g) => g.X0).ToList();
			double num5 = e.VrijeRuimtes.Max((FreeSpace r) => r.Y1);
			double[] array12 = Templates.Reeks(0.03, Math.Max(0.035, list[0].X1 - 0.01), Math.Max(2, num - 1));
			double[] array13 = Templates.Reeks(list[list.Count - 1].X0 + 0.006, list[list.Count - 1].X1 - 0.006, 2);
			double[] array14 = Plus(num5, new double[4] { 0.01, 0.04, 0.08, 0.12 }.Take(num));
			double[] array15 = Templates.Reeks(0.08, Math.Max(0.09, yMax - num5 - 0.02), num);
			IEnumerable<int> enumerable4 = new int[4] { 2, 3, 4, 5 }.Take(num);
			string[] patterns = Patterns;
			foreach (string pat3 in patterns)
			{
				string[] array3 = new string[2] { "flat", "tapered" };
				foreach (string shape3 in array3)
				{
					double[] array4 = array12;
					foreach (double a2 in array4)
					{
						double[] array5 = array13;
						foreach (double s in array5)
						{
							double[] array10 = array14;
							foreach (double h3 in array10)
							{
								double[] array16 = array15;
								foreach (double dh2 in array16)
								{
									foreach (int v2 in enumerable4)
									{
										Voeg(pat3, shape3, $"left {Mm(a2)}, support {Mm(s)}, bottom {Mm(h3)}, depth {Mm(dh2)}, {v2} panels", () =>
										{
											if (h3 + dh2 > yMax + 1E-09)
											{
												throw new InvalidOperationException();
											}
											return Octatube(e, pat3, shape3, a2, s, h3, dh2, v2);
										});
									}
								}
							}
						}
					}
				}
			}
			break;
		}
		case "Mammoet":
		{
			LoadPoint lastpunt = e.Lastpunt;
			double[] array = Templates.Reeks(lastpunt.YMin + 0.02, Math.Max(lastpunt.YMin + 0.03, yMax - 0.1), num);
			double[] array2 = Templates.Reeks(0.08, 0.3, num);
			IEnumerable<int> enumerable = new int[4] { 2, 3, 4, 5 }.Take(num);
			IEnumerable<int> enumerable2 = new int[4] { 2, 3, 4, 5 }.Take(num);
			string[] patterns = Patterns;
			foreach (string pat in patterns)
			{
				string[] array3 = new string[2] { "flat", "tapered" };
				foreach (string shape in array3)
				{
					double[] array4 = array;
					foreach (double h in array4)
					{
						double[] array5 = array2;
						foreach (double j2 in array5)
						{
							foreach (int a in enumerable)
							{
								foreach (int b in enumerable2)
								{
									Voeg(pat, shape, $"tower {Mm(h)}, jib depth {Mm(j2)}, {a} tower / {b} jib panels", () =>
									{
										if (h + j2 > yMax + 1E-09)
										{
											throw new InvalidOperationException();
										}
										return Mammoet(e, pat, shape, h, j2, a, b);
									});
								}
							}
						}
					}
				}
			}
			break;
		}
		}
		return uit;
		static string Mm(double num6)
		{
			return $"{num6 * 1000.0:0}";
		}
		void Voeg(string text, string text2, string desc, Func<Truss> bouw)
		{
			Truss truss;
			try
			{
				truss = bouw();
			}
			catch (Exception ex) when ((ex is InvalidOperationException || ex is ArgumentException || ex is KeyNotFoundException) ? true : false)
			{
				return;
			}
			if (truss.GetDeterminacy().Degree < 0)
			{
				AutoMembers.Apply(truss, minimal: true);
			}
			if (truss.GetDeterminacy().Degree >= 0)
			{
				truss.Eisen = e.Clone();
				if (e.GeometryOk(truss))
				{
					truss.Title = $"{e.Project}: {text}, {text2}, {desc}";
					uit.Add(new Layout(text, text2, desc, truss));
				}
			}
		}
	}

	public static List<GeneratedDesign> Run(Requirements e, Materiaal fallback, AnalysisSettings a, OptimizerSettings o, int level, CancellationToken ct, IProgress<GeneratorProgress>? progress, bool threeD = false, double torsionMm = 0.0)
	{
		List<Layout> layouts = Layouts(e, level, threeD);
		if (torsionMm > 0.0)
		{
			layouts = layouts.Select((Layout l) => l with
			{
				Model = Torsion.Apply(l.Model, torsionMm)
			}).ToList();
		}
		OptimizerSettings quick = o.Clone();
		quick.Iterations = 4;
		quick.RespectSheets = false;
		List<(double steel, double alu, List<Candidate> cands)> combos = Optimizer.ThicknessCombos(quick);
		ConcurrentBag<GeneratedDesign> alle = new ConcurrentBag<GeneratedDesign>();
		Stopwatch sw = Stopwatch.StartNew();
		int klaar = 0;
		int geldig = 0;
		GeneratedDesign beste = null;
		object slot = new object();
		ParallelOptions parallelOptions = new ParallelOptions
		{
			CancellationToken = ct,
			MaxDegreeOfParallelism = Environment.ProcessorCount
		};
		try
		{
			Parallel.For(0, layouts.Count, parallelOptions, (int i) =>
			{
				Layout layout = layouts[i];
				OptimizerResult result;
				try
				{
					result = Optimizer.Run(layout.Model, fallback, a, quick, ct, null, null, combos);
				}
				catch (InvalidOperationException)
				{
					result = new OptimizerResult
					{
						Model = layout.Model
					};
				}
				GeneratedDesign generatedDesign = new GeneratedDesign(i + 1, layout.Pattern, layout.Shape, layout.Description, result);
				alle.Add(generatedDesign);
				GeneratorProgress value;
				lock (slot)
				{
					klaar++;
					bool newBest = false;
					if (generatedDesign.Valid)
					{
						geldig++;
						if ((object)beste == null || generatedDesign.Mass < beste.Mass)
						{
							beste = generatedDesign;
							newBest = true;
						}
					}
					value = new GeneratorProgress(klaar, layouts.Count, geldig, generatedDesign, beste, newBest, sw.Elapsed);
				}
				progress?.Report(value);
			});
		}
		catch (OperationCanceledException)
		{
		}
		return (from x in alle
			where x.Valid
			orderby x.Mass
			select x).ToList();
	}
}
