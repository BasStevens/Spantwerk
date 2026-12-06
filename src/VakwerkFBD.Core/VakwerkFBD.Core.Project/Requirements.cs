using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Project;

public class Requirements
{
	private static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
	{
		WriteIndented = false
	};

	public static readonly string[] Algemeen = new string[5] { "Test load at least 70 kg, static; failure = more than 80 mm deflection after first loading.", "Winner: highest carried load divided by own weight (efficiency).", "Per group one sheet of steel DC01 and one sheet of aluminium 1050A (2 mm), 1000 x 500 mm +/- 10 mm.", "Bolts M4 / M5 x 12 / 16 mm (8.8, socket head), nuts DIN 934, washers DIN 125/325.", "Machines: punch, press brake, guillotine. Strip max. 990 mm (longer: two parts)." };

	[JsonPropertyName("project")]
	public string Project { get; set; } = "";

	[JsonPropertyName("titel")]
	public string Titel { get; set; } = "";

	[JsonPropertyName("opdracht")]
	public string Opdracht { get; set; } = "";

	[JsonPropertyName("pallet")]
	public Pallet Pallet { get; set; } = new Pallet();

	[JsonPropertyName("bouwruimte")]
	public BuildSpace Bouwruimte { get; set; } = new BuildSpace();

	[JsonPropertyName("vrije_ruimtes")]
	public List<FreeSpace> VrijeRuimtes { get; set; } = new List<FreeSpace>();

	[JsonPropertyName("cirkels")]
	public List<CircleSpace> Cirkels { get; set; } = new List<CircleSpace>();

	[JsonPropertyName("grondplaten")]
	public List<BasePlate> Grondplaten { get; set; } = new List<BasePlate>();

	[JsonPropertyName("lastpunt")]
	public LoadPoint Lastpunt { get; set; } = new LoadPoint();

	[JsonPropertyName("massa")]
	public double Massa { get; set; } = 70.0;

	[JsonPropertyName("doorzak_max")]
	public double DoorzakMax { get; set; } = 80.0;

	[JsonPropertyName("max_strook")]
	public double MaxStrook { get; set; } = 0.99;

	[JsonPropertyName("aannames")]
	public List<string> Aannames { get; set; } = new List<string>();

	public static IReadOnlyList<string> ProjectNames { get; } = new string[3] { "KUBO", "Octatube", "Mammoet" };

	public Requirements Clone()
	{
		return JsonSerializer.Deserialize<Requirements>(JsonSerializer.Serialize(this, Opts), Opts);
	}

	public static Requirements Default(string naam)
	{
		return naam.ToLowerInvariant() switch
		{
			"kubo" => new Requirements
			{
				Project = "KUBO",
				Titel = "KUBO greenhouse roof truss",
				Opdracht = "Lightest possible roof truss that rests on the ground on two sides and carries a heating element (70 kg, round wooden shape 250 x 250 mm). Free space 900 x 700 mm to keep clear, maximum height 1200 mm.",
				Bouwruimte = new BuildSpace
				{
					X0 = 0.0,
					X1 = 1.2,
					YMax = 1.2
				},
				VrijeRuimtes = 
				{
					new FreeSpace
					{
						Naam = "free space 900 x 700",
						X0 = 0.15,
						X1 = 1.05,
						Y0 = 0.0,
						Y1 = 0.7
					}
				},
				Cirkels = 
				{
					new CircleSpace
					{
						Naam = "heating element d 250",
						X = 0.6,
						Y = 0.93,
						D = 0.25
					}
				},
				Grondplaten = 
				{
					new BasePlate
					{
						Naam = "base plate left (M10)",
						X0 = 0.0,
						X1 = 0.25
					},
					new BasePlate
					{
						Naam = "base plate right (M10)",
						X0 = 0.95,
						X1 = 1.2
					}
				},
				Lastpunt = new LoadPoint
				{
					Soort = "buis",
					X = 0.6,
					Dx = 0.125,
					YMin = 1.055,
					Naam = "heating element (hung from the nodes above)"
				},
				Aannames = { "Height of the heating element centre 930 mm: measured from figure 5 (not to scale).", "Base plates 250 mm wide at both pallet edges (figure 5: 250 mm)." }
			}, 
			"octatube" => new Requirements
			{
				Project = "Octatube",
				Titel = "Octatube roof with cantilever",
				Opdracht = "Lightest possible roof structure (preferably 3D pyramid shapes) resting on the ground on two sides, with a cantilever on one side where 70 kg hangs from a carabiner. Free spaces 700 x 700 and 300 x 700 mm, at most 400 mm above the free space.",
				Bouwruimte = new BuildSpace
				{
					X0 = 0.0,
					X1 = 1.2,
					YMax = 1.1
				},
				VrijeRuimtes = 
				{
					new FreeSpace
					{
						Naam = "free space 700 x 700",
						X0 = 0.15,
						X1 = 0.85,
						Y0 = 0.0,
						Y1 = 0.7
					},
					new FreeSpace
					{
						Naam = "free space 300 x 700",
						X0 = 0.9,
						X1 = 1.2,
						Y0 = 0.0,
						Y1 = 0.7
					}
				},
				Grondplaten = 
				{
					new BasePlate
					{
						Naam = "base plate with bolts (M10)",
						X0 = 0.0,
						X1 = 0.15
					},
					new BasePlate
					{
						Naam = "base plate between the spaces",
						X0 = 0.85,
						X1 = 0.9
					}
				},
				Lastpunt = new LoadPoint
				{
					Soort = "haak",
					X = 1.15,
					Dx = 0.05,
					YMin = 0.7,
					Naam = "carabiner at the cantilever"
				},
				Aannames = { "Position of the free spaces and the second base plate: assumed from figure 7 (not to scale, the sizes 250 + 700 + 300 do not fit together on 1200 mm).", "Load point (carabiner) 50 mm from the end of the cantilever, above the 300 mm space." }
			}, 
			"mammoet" => new Requirements
			{
				Project = "Mammoet",
				Titel = "Mammoet quay crane",
				Opdracht = "Lightest possible quay crane that lifts 70 kg (static) over the water. The ground is the ballast; the base plate (M10 in 250 x 250 mm) ends at 'the water'. Under the load a rotationally symmetric shape must hang free.",
				Bouwruimte = new BuildSpace
				{
					X0 = 0.0,
					X1 = 0.9,
					YMax = 1.0
				},
				VrijeRuimtes = 
				{
					new FreeSpace
					{
						Naam = "water (no supports or members)",
						X0 = 0.25,
						X1 = 0.9,
						Y0 = -0.05,
						Y1 = 0.0
					},
					new FreeSpace
					{
						Naam = "free space under the load",
						X0 = 0.6,
						X1 = 0.9,
						Y0 = 0.0,
						Y1 = 0.4
					}
				},
				Grondplaten = 
				{
					new BasePlate
					{
						Naam = "base plate (M10, 250 x 250)",
						X0 = 0.0,
						X1 = 0.25
					}
				},
				Lastpunt = new LoadPoint
				{
					Soort = "haak",
					X = 0.75,
					Dx = 0.03,
					YMin = 0.4,
					Naam = "carabiner above the water"
				},
				Aannames = { "Figure 3 (Mammoet build space) is not in the booklet text: reach 500 mm beyond the quay, hook at least 400 mm high, free space 300 mm wide under the hook and maximum height 1000 mm are ASSUMPTIONS. Measure the test rig in the workshop." }
			}, 
			_ => throw new ArgumentException("Unknown project: " + naam), 
		};
	}

	private static (double x, double y) XY(Truss t, string n)
	{
		Vec3 vec = t.P(n);
		if (t.Dim != 3)
		{
			return (x: vec.X, y: vec.Y);
		}
		return (x: vec.X, y: vec.Z);
	}

	public static double SegmentInRect((double x, double y) p, (double x, double y) q, double x0, double x1, double y0, double y1)
	{
		double num = 0.0;
		double num2 = 1.0;
		double num3 = q.x - p.x;
		double num4 = q.y - p.y;
		(double, double)[] array = new (double, double)[4]
		{
			(0.0 - num3, p.x - x0),
			(num3, x1 - p.x),
			(0.0 - num4, p.y - y0),
			(num4, y1 - p.y)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (num5, num6) = array[i];
			if (Math.Abs(num5) < 1E-15)
			{
				if (num6 < 0.0)
				{
					return 0.0;
				}
				continue;
			}
			double val = num6 / num5;
			if (num5 < 0.0)
			{
				num = Math.Max(num, val);
			}
			else
			{
				num2 = Math.Min(num2, val);
			}
		}
		return Math.Max(0.0, num2 - num) * Math.Sqrt(num3 * num3 + num4 * num4);
	}

	public static double SegmentPointDistance((double x, double y) p, (double x, double y) q, (double x, double y) c)
	{
		double num = q.x - p.x;
		double num2 = q.y - p.y;
		double num3 = num * num + num2 * num2;
		double num4 = ((num3 < 1E-18) ? 0.0 : Math.Max(0.0, Math.Min(1.0, ((c.x - p.x) * num + (c.y - p.y) * num2) / num3)));
		double num5 = p.x + num4 * num - c.x;
		double num6 = p.y + num4 * num2 - c.y;
		return Math.Sqrt(num5 * num5 + num6 * num6);
	}

	public List<RequirementCheck> Check(Truss t, double? voorspeldKg = null, double? doorzakMm = null, double marge = 0.003)
	{
		List<RequirementCheck> list = new List<RequirementCheck>();
		if (t.NodeCount == 0)
		{
			list.Add(new RequirementCheck("model", Ok: false, "No nodes yet.", IsWarning: false));
			return list;
		}
		Dictionary<string, (double x, double y)> pts = t.NodeNames.ToDictionary((string n) => n, (string n) => XY(t, n));
		BuildSpace b = Bouwruimte;
		List<string> list2 = (from kv in pts
			where kv.Value.x < b.X0 - 1E-06 || kv.Value.x > b.X1 + 1E-06 || kv.Value.y < -1E-06 || kv.Value.y > b.YMax + 1E-06
			select kv.Key).ToList();
		double num = pts.Values.Max(((double x, double y) tuple2) => tuple2.y);
		list.Add(new RequirementCheck("Bouwruimte", list2.Count == 0, (list2.Count == 0) ? $"all nodes within {b.X0 * 1000.0:0}-{b.X1 * 1000.0:0} mm, height {num * 1000.0:0} mm (max. {b.YMax * 1000.0:0})" : ("nodes outside the build space: " + string.Join(", ", list2.Take(8)) + ((list2.Count > 8) ? " ..." : "")), IsWarning: false));
		List<string> list3 = new List<string>();
		foreach (Member member in t.Members)
		{
			(double, double) p = pts[member.A];
			(double, double) q = pts[member.B];
			bool flag = false;
			foreach (FreeSpace vrijeRuimte in VrijeRuimtes)
			{
				double y = vrijeRuimte.Y0 + ((vrijeRuimte.Y0 > -1E-09) ? marge : (-1.0));
				if (SegmentInRect(p, q, vrijeRuimte.X0 + marge, vrijeRuimte.X1 - marge, y, vrijeRuimte.Y1 - marge) > 1E-06)
				{
					list3.Add($"{member.A}-{member.B} through {vrijeRuimte.Naam}");
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			foreach (CircleSpace cirkel in Cirkels)
			{
				double num2 = SegmentPointDistance(p, q, (x: cirkel.X, y: cirkel.Y));
				if (num2 < cirkel.D / 2.0 + marge)
				{
					list3.Add($"{member.A}-{member.B} through {cirkel.Naam} ({num2 * 1000.0:0} mm from the centre)");
					break;
				}
			}
		}
		list.Add(new RequirementCheck("Vrije ruimte", list3.Count == 0, (list3.Count == 0) ? "no member passes through the free space" : (string.Join("; ", list3.Take(6)) + ((list3.Count > 6) ? $" (and {list3.Count - 6} more)" : "")), IsWarning: false));
		List<string> list4 = new List<string>();
		foreach (string key in t.SupportsByNode.Keys)
		{
			var (x, num3) = pts[key];
			if (Math.Abs(num3) > 0.005 || !Grondplaten.Any((BasePlate g) => g.X0 - 1E-06 <= x && x <= g.X1 + 1E-06))
			{
				list4.Add($"{key} ({x * 1000.0:0}; {num3 * 1000.0:0})");
			}
		}
		List<RequirementCheck> list5 = list;
		bool ok = t.SupportsByNode.Count > 0 && list4.Count == 0;
		string text;
		if (t.SupportsByNode.Count != 0)
		{
			text = ((list4.Count == 0) ? $"{t.SupportsByNode.Count} supports, all on a base plate" : ("not on a base plate: " + string.Join(", ", list4.Take(6))));
		}
		else
		{
			text = "no supports";
		}
		list5.Add(new RequirementCheck("Opleggingen op de grondplaten", ok, text, IsWarning: false));
		LoadPoint lp = Lastpunt;
		Dictionary<string, Vec3> dictionary = t.Loads.Where((KeyValuePair<string, Vec3> kv) => kv.Value.Length > 1E-09).ToDictionary((KeyValuePair<string, Vec3> kv) => kv.Key, (KeyValuePair<string, Vec3> kv) => kv.Value);
		List<string> list6 = dictionary.Keys.Where((string k) => Math.Abs(pts[k].x - lp.X) > lp.Dx + 1E-06 || pts[k].y < lp.YMin - 1E-06).ToList();
		double num4 = dictionary.Values.Sum((Vec3 v) => v.Length);
		double num5 = Massa * 9.81 / 1000.0;
		list.Add(new RequirementCheck(Text: (dictionary.Count == 0) ? "no load on the model" : ((list6.Count != 0) ? $"load at the wrong place: {string.Join(", ", list6)} (load point x = {lp.X * 1000.0:0} +/- {lp.Dx * 1000.0:0} mm, height >= {lp.YMin * 1000.0:0} mm)" : ($"{lp.Naam}: node {string.Join(", ", dictionary.Keys.OrderBy((string k) => k, StringComparer.Ordinal))}, total {num4:0.000} kN" + ((Math.Abs(num4 - num5) > 0.002 * num5) ? $" (required {num5:0.000} kN = {Massa:0.#} kg)" : ""))), Name: "Last op het lastpunt", Ok: dictionary.Count > 0 && list6.Count == 0, IsWarning: false));
		List<Member> list7 = t.Members.Where((Member m) => t.Length(m) > MaxStrook - 0.02).ToList();
		list.Add(new RequirementCheck("Strooklengte", list7.Count == 0, (list7.Count == 0) ? "all members fit on a 1000 mm sheet" : ("longer than the sheet (two parts needed): " + string.Join(", ", from m in list7.Take(5)
			select $"{m.A}-{m.B} {t.Length(m) * 1000.0:0} mm")), IsWarning: true));
		if (voorspeldKg.HasValue)
		{
			double valueOrDefault = voorspeldKg.GetValueOrDefault();
			list.Add(new RequirementCheck("Draagt de testlast", valueOrDefault >= Massa, $"predicted {valueOrDefault:0} kg (required {Massa:0.#} kg)", IsWarning: false));
		}
		if (doorzakMm.HasValue)
		{
			double valueOrDefault2 = doorzakMm.GetValueOrDefault();
			list.Add(new RequirementCheck("Doorzakking", valueOrDefault2 <= DoorzakMax, $"{valueOrDefault2:0.0} mm at the test load (max. {DoorzakMax:0.#} mm)", IsWarning: false));
		}
		return list;
	}

	public bool GeometryOk(Truss t)
	{
		return (from c in Check(t)
			where !c.IsWarning
			select c).All((RequirementCheck c) => c.Ok);
	}
}
