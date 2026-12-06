using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.IO;

public static class StepExport
{
	private sealed class Step
	{
		public readonly List<string> R = new List<string>();

		public string Add(string s)
		{
			R.Add(s);
			return $"#{R.Count}";
		}

		public string Pt(Vec3 p)
		{
			return Add($"CARTESIAN_POINT('',({F(p.X)},{F(p.Y)},{F(p.Z)}))");
		}

		public string Dr(Vec3 d)
		{
			Vec3 vec = d.Normalized();
			return Add($"DIRECTION('',({F(vec.X)},{F(vec.Y)},{F(vec.Z)}))");
		}

		public string Ax2(Vec3 o, Vec3 z, Vec3 x)
		{
			string value = Pt(o);
			string value2 = Dr(z);
			string value3 = Dr(x);
			return Add($"AXIS2_PLACEMENT_3D('',{value},{value2},{value3})");
		}

		public string Vertex(Vec3 p)
		{
			string text = Pt(p);
			return Add("VERTEX_POINT(''," + text + ")");
		}

		public string LijnRand(string va, Vec3 pa, string vb, Vec3 pb)
		{
			string value = Pt(pa);
			string text = Dr(pb - pa);
			string value2 = Add("VECTOR(''," + text + ",1.)");
			string value3 = Add($"LINE('',{value},{value2})");
			return Add($"EDGE_CURVE('',{va},{vb},{value3},.T.)");
		}

		public string Oe(string edge, bool richting)
		{
			return Add($"ORIENTED_EDGE('',*,*,{edge},{(richting ? ".T." : ".F.")})");
		}

		public string Loop(IEnumerable<string> oes)
		{
			return Add("EDGE_LOOP('',(" + string.Join(",", oes) + "))");
		}

		public string Vlak(Vec3 o, Vec3 n, Vec3 x, string buiten, IEnumerable<string> gaten)
		{
			List<string> list = new List<string> { Add("FACE_OUTER_BOUND(''," + buiten + ",.T.)") };
			foreach (string item in gaten)
			{
				list.Add(Add("FACE_BOUND(''," + item + ",.T.)"));
			}
			string text = Ax2(o, n, x);
			string value = Add("PLANE(''," + text + ")");
			return Add($"ADVANCED_FACE('',({string.Join(",", list)}),{value},.T.)");
		}
	}

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private static Vec3 Sw(Vec3 v)
	{
		return new Vec3(v.X, v.Z, 0.0 - v.Y);
	}

	private static (Vec3 p1, Vec3 p2) Frame(Vec3 e, int dim)
	{
		Vec3 item;
		if (dim == 2)
		{
			item = new Vec3(0.0, 1.0, 0.0);
		}
		else
		{
			Vec3 o = ((Math.Abs(e.Z) < 0.9) ? new Vec3(0.0, 0.0, 1.0) : new Vec3(1.0, 0.0, 0.0));
			item = e.Cross(o).Normalized();
		}
		return (p1: item.Cross(e).Normalized(), p2: item);
	}

	private static string G(double v)
	{
		return v.ToString("0.######", Inv);
	}

	public static List<CadStaaf> Staven(Truss t)
	{
		Dictionary<string, Vec3> dictionary = t.Nodes.ToDictionary((KeyValuePair<string, Vec3> kv) => kv.Key, (KeyValuePair<string, Vec3> kv) => (t.Dim != 2) ? (kv.Value * 1000.0) : new Vec3(kv.Value.X * 1000.0, 0.0, kv.Value.Y * 1000.0));
		double val = 1000.0;
		if (dictionary.Count > 0)
		{
			List<Vec3> source = dictionary.Values.ToList();
			val = Math.Max(Math.Max(source.Max((Vec3 p) => p.X) - source.Min((Vec3 p) => p.X), source.Max((Vec3 p) => p.Y) - source.Min((Vec3 p) => p.Y)), source.Max((Vec3 p) => p.Z) - source.Min((Vec3 p) => p.Z));
		}
		val = Math.Max(val, 1.0);
		double num = Math.Max(10.0, Templates.PyRound(0.01 * val / 5.0, 0) * 5.0);
		double num2 = Math.Max(1.0, Templates.PyRound(num / 10.0, 1));
		List<CadStaaf> list = new List<CadStaaf>();
		foreach (Member member in t.Members)
		{
			Vec3 vec = dictionary[member.A];
			Vec3 vec2 = dictionary[member.B] - vec;
			double length = vec2.Length;
			if (!(length < 1E-06))
			{
				Vec3 vec3 = vec2 * (1.0 / length);
				(Vec3 p1, Vec3 p2) tuple = Frame(vec3, t.Dim);
				Vec3 item = tuple.p1;
				Vec3 item2 = tuple.p2;
				Profiel profiel = (t.Profiles.TryGetValue(member, out string value) ? Profielen.Zoek(value) : null);
				if (profiel != null)
				{
					double b = ((profiel.Vorm == "buis") ? profiel.H : profiel.B);
					list.Add(new CadStaaf(member, $"{member.A}-{member.B} {profiel.Naam}", profiel.Naam, profiel.H, b, profiel.T, Sw(vec), Sw(vec3), Sw(item), Sw(item2), length, profiel.Vorm));
					continue;
				}
				string text = value ?? $"koker {G(num)}x{G(num)}x{G(num2)} (geen profiel)";
				list.Add(new CadStaaf(member, $"{member.A}-{member.B} {text}", text, num, num, num2, Sw(vec), Sw(vec3), Sw(item), Sw(item2), length));
			}
		}
		return list;
	}

	public static string Naam(string t)
	{
		string text = Regex.Replace(t, "[^A-Za-z0-9 .,_+\\-x()]", "_");
		if (text.Length <= 120)
		{
			return text;
		}
		return text.Substring(0, 120);
	}

	public static string F(double x)
	{
		if (Math.Abs(x) < 5E-10)
		{
			x = 0.0;
		}
		return x.ToString("F6", Inv).TrimEnd('0');
	}

	public static List<List<(double u, double w)>> Doorsnede(CadStaaf s)
	{
		double h = s.H;
		double b = s.B;
		double t = s.T;
		if (s.Vorm == "2L" || s.Vorm == "2U")
		{
			double num = 2.0;
			double num2 = 2.0 * t + num;
			List<(double, double)> list = ((s.Vorm == "2L") ? new List<(double, double)>
			{
				((0.0 - b) / 2.0, 0.0),
				(b / 2.0, 0.0),
				(b / 2.0, t),
				(num2 / 2.0, t),
				(num2 / 2.0, h),
				((0.0 - num2) / 2.0, h),
				((0.0 - num2) / 2.0, t),
				((0.0 - b) / 2.0, t)
			} : new List<(double, double)>
			{
				((0.0 - b) / 2.0, 0.0),
				(b / 2.0, 0.0),
				(b / 2.0, t),
				(num2 / 2.0, t),
				(num2 / 2.0, h - t),
				(b / 2.0, h - t),
				(b / 2.0, h),
				((0.0 - b) / 2.0, h),
				((0.0 - b) / 2.0, h - t),
				((0.0 - num2) / 2.0, h - t),
				((0.0 - num2) / 2.0, t),
				((0.0 - b) / 2.0, t)
			}).Select(((double x, double y) q) => (u: q.y - h / 2.0, w: q.x)).ToList();
			double num3 = 0.0;
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				num3 += list[num4].Item1 * list[(num4 + 1) % list.Count].Item2 - list[(num4 + 1) % list.Count].Item1 * list[num4].Item2;
			}
			if (num3 < 0.0)
			{
				list.Reverse();
			}
			return new List<List<(double, double)>> { list };
		}
		if (s.Vorm == "U" || s.Vorm == "hoek")
		{
			List<(double, double)> source;
			double cx;
			double cy;
			if (s.Vorm == "U")
			{
				source = new List<(double, double)>
				{
					(0.0, 0.0),
					(b, 0.0),
					(b, t),
					(t, t),
					(t, h - t),
					(b, h - t),
					(b, h),
					(0.0, h)
				};
				cx = b / 2.0;
				cy = h / 2.0;
			}
			else
			{
				source = new List<(double, double)>
				{
					(0.0, 0.0),
					(h, 0.0),
					(h, t),
					(t, t),
					(t, h),
					(0.0, h)
				};
				cx = h / 2.0;
				cy = h / 2.0;
			}
			List<(double, double)> list2 = source.Select(((double x, double y) q) => (u: q.y - cy, w: q.x - cx)).ToList();
			double num5 = 0.0;
			for (int num6 = 0; num6 < list2.Count; num6++)
			{
				(double, double) tuple = list2[num6];
				double item = tuple.Item1;
				double item2 = tuple.Item2;
				(double, double) tuple2 = list2[(num6 + 1) % list2.Count];
				double item3 = tuple2.Item1;
				double item4 = tuple2.Item2;
				num5 += item * item4 - item3 * item2;
			}
			if (num5 < 0.0)
			{
				list2.Reverse();
			}
			return new List<List<(double, double)>> { list2 };
		}
		List<List<(double, double)>> list3 = new List<List<(double, double)>>
		{
			new List<(double, double)>
			{
				((0.0 - h) / 2.0, (0.0 - b) / 2.0),
				(h / 2.0, (0.0 - b) / 2.0),
				(h / 2.0, b / 2.0),
				((0.0 - h) / 2.0, b / 2.0)
			}
		};
		if (h > 2.0 * t + 1E-06 && b > 2.0 * t + 1E-06)
		{
			list3.Add(new List<(double, double)>
			{
				((0.0 - h) / 2.0 + t, (0.0 - b) / 2.0 + t),
				((0.0 - h) / 2.0 + t, b / 2.0 - t),
				(h / 2.0 - t, b / 2.0 - t),
				(h / 2.0 - t, (0.0 - b) / 2.0 + t)
			});
		}
		return list3;
	}

	private static string Buis(Step S, CadStaaf s)
	{
		Vec3 a = s.A;
		Vec3 e = s.E;
		Vec3 p1 = s.P1;
		double l = s.L;
		double num = s.H / 2.0;
		double num2 = Math.Max(num - s.T, 0.0);
		Vec3 o = a + l * e;
		List<string> list = new List<string>();
		(string v, Vec3 p, string c) tuple = Cirkel(a, num);
		string item = tuple.v;
		Vec3 item2 = tuple.p;
		string item3 = tuple.c;
		(string v, Vec3 p, string c) tuple2 = Cirkel(o, num);
		string item4 = tuple2.v;
		Vec3 item5 = tuple2.p;
		string item6 = tuple2.c;
		string edge = S.LijnRand(item, item2, item4, item5);
		string value = S.Ax2(a, e, p1);
		string cyl = S.Add($"CYLINDRICAL_SURFACE('',{value},{F(num)})");
		string lp = S.Loop(new string[4]
		{
			S.Oe(item3, richting: true),
			S.Oe(edge, richting: true),
			S.Oe(item6, richting: false),
			S.Oe(edge, richting: false)
		});
		list.Add(Vlak(lp, cyl, richting: true));
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		if (num2 > 1E-06)
		{
			(string v, Vec3 p, string c) tuple3 = Cirkel(a, num2);
			string item7 = tuple3.v;
			Vec3 item8 = tuple3.p;
			string item9 = tuple3.c;
			(string v, Vec3 p, string c) tuple4 = Cirkel(o, num2);
			string item10 = tuple4.v;
			Vec3 item11 = tuple4.p;
			string item12 = tuple4.c;
			string edge2 = S.LijnRand(item7, item8, item10, item11);
			string value2 = S.Ax2(a, e, p1);
			string cyl2 = S.Add($"CYLINDRICAL_SURFACE('',{value2},{F(num2)})");
			string lp2 = S.Loop(new string[4]
			{
				S.Oe(edge2, richting: true),
				S.Oe(item12, richting: true),
				S.Oe(edge2, richting: false),
				S.Oe(item9, richting: false)
			});
			list.Add(Vlak(lp2, cyl2, richting: false));
			list2.Add(S.Loop(new string[1] { S.Oe(item9, richting: true) }));
			list3.Add(S.Loop(new string[1] { S.Oe(item12, richting: false) }));
		}
		list.Add(S.Vlak(a, -e, p1, S.Loop(new string[1] { S.Oe(item3, richting: false) }), list2));
		list.Add(S.Vlak(o, e, p1, S.Loop(new string[1] { S.Oe(item6, richting: true) }), list3));
		string value3 = S.Add("CLOSED_SHELL('',(" + string.Join(",", list) + "))");
		return S.Add($"MANIFOLD_SOLID_BREP('{Naam(s.Naam)}',{value3})");
		(string v, Vec3 p, string c) Cirkel(Vec3 vec2, double r)
		{
			Vec3 vec = vec2 + r * p1;
			string text = S.Vertex(vec);
			string value4 = S.Ax2(vec2, e, p1);
			string value5 = S.Add($"CIRCLE('',{value4},{F(r)})");
			return (v: text, p: vec, c: S.Add($"EDGE_CURVE('',{text},{text},{value5},.T.)"));
		}
		string Vlak(string text, string value5, bool richting)
		{
			string value4 = S.Add("FACE_OUTER_BOUND(''," + text + ",.T.)");
			return S.Add($"ADVANCED_FACE('',({value4}),{value5},{(richting ? ".T." : ".F.")})");
		}
	}

	private static string Prisma(Step S, CadStaaf s)
	{
		List<List<(double, double)>> list = Doorsnede(s);
		List<List<Vec3>> list2 = new List<List<Vec3>>();
		List<List<string>> list3 = new List<List<string>>();
		List<List<string>> list4 = new List<List<string>>();
		List<List<string>> list5 = new List<List<string>>();
		foreach (List<(double, double)> item4 in list)
		{
			int count = item4.Count;
			List<Vec3> list6 = item4.Select(((double u, double w) q) => Wp(q.u, q.w, 0.0)).ToList();
			List<Vec3> list7 = item4.Select(((double u, double w) q) => Wp(q.u, q.w, s.L)).ToList();
			List<string> list8 = list6.Select(S.Vertex).ToList();
			List<string> list9 = list7.Select(S.Vertex).ToList();
			List<string> list10 = new List<string>();
			for (int num = 0; num < count; num++)
			{
				list10.Add(S.LijnRand(list8[num], list6[num], list8[(num + 1) % count], list6[(num + 1) % count]));
			}
			List<string> list11 = new List<string>();
			for (int num2 = 0; num2 < count; num2++)
			{
				list11.Add(S.LijnRand(list9[num2], list7[num2], list9[(num2 + 1) % count], list7[(num2 + 1) % count]));
			}
			List<string> list12 = new List<string>();
			for (int num3 = 0; num3 < count; num3++)
			{
				list12.Add(S.LijnRand(list8[num3], list6[num3], list9[num3], list7[num3]));
			}
			list2.Add(list6);
			list3.Add(list10);
			list4.Add(list11);
			list5.Add(list12);
		}
		List<(Vec3, Vec3, Vec3, string)> list13 = new List<(Vec3, Vec3, Vec3, string)>();
		for (int num4 = 0; num4 < list.Count; num4++)
		{
			int count2 = list[num4].Count;
			for (int num5 = 0; num5 < count2; num5++)
			{
				int index = (num5 + 1) % count2;
				Vec3 item = list2[num4][index] - list2[num4][num5];
				Vec3 item2 = item.Cross(s.E).Normalized();
				string text = S.Oe(list3[num4][num5], richting: true);
				string text2 = S.Oe(list5[num4][index], richting: true);
				string text3 = S.Oe(list4[num4][num5], richting: false);
				string text4 = S.Oe(list5[num4][num5], richting: false);
				string item3 = S.Loop(new string[4] { text, text2, text3, text4 });
				list13.Add((list2[num4][num5], item, item2, item3));
			}
		}
		List<string> list14 = new List<string>();
		foreach (var item5 in list13)
		{
			list14.Add(S.Vlak(item5.Item1, item5.Item3, item5.Item2, item5.Item4, Array.Empty<string>()));
		}
		List<string> list15 = new List<string>();
		for (int num6 = 0; num6 < list.Count; num6++)
		{
			list15.Add(S.Loop(list4[num6].Select((string x) => S.Oe(x, richting: true)).ToList()));
		}
		List<string> list16 = new List<string>();
		for (int num7 = 0; num7 < list.Count; num7++)
		{
			list16.Add(S.Loop((from x in Enumerable.Reverse(list3[num7])
				select S.Oe(x, richting: false)).ToList()));
		}
		list14.Add(S.Vlak(s.A + s.L * s.E, s.E, s.P1, list15[0], list15.Skip(1)));
		list14.Add(S.Vlak(s.A, -s.E, s.P1, list16[0], list16.Skip(1)));
		string value = S.Add("CLOSED_SHELL('',(" + string.Join(",", list14) + "))");
		return S.Add($"MANIFOLD_SOLID_BREP('{Naam(s.Naam)}',{value})");
		Vec3 Wp(double u, double w, double z)
		{
			return s.A + u * s.P1 + w * s.P2 + z * s.E;
		}
	}

	public static string StepTekst(IReadOnlyList<CadStaaf> st, string naam = "Vakwerk", string auteur = "VakwerkFBD", DateTime? tijd = null)
	{
		Step S = new Step();
		string text = S.Add("APPLICATION_CONTEXT('core data for automotive mechanical design processes')");
		S.Add("APPLICATION_PROTOCOL_DEFINITION('international standard','automotive_design',2000," + text + ")");
		string value = S.Add("PRODUCT_CONTEXT(''," + text + ",'mechanical')");
		string text2 = S.Add($"PRODUCT('{Naam(naam)}','{Naam(naam)}','',({value}))");
		S.Add("PRODUCT_RELATED_PRODUCT_CATEGORY('part',$,(" + text2 + "))");
		string value2 = S.Add("PRODUCT_DEFINITION_FORMATION('',''," + text2 + ")");
		string value3 = S.Add("PRODUCT_DEFINITION_CONTEXT('part definition'," + text + ",'design')");
		string text3 = S.Add($"PRODUCT_DEFINITION('design','',{value2},{value3})");
		string value4 = S.Add("PRODUCT_DEFINITION_SHAPE('',''," + text3 + ")");
		string text4 = S.Add("( LENGTH_UNIT() NAMED_UNIT(*) SI_UNIT(.MILLI.,.METRE.) )");
		string value5 = S.Add("( NAMED_UNIT(*) PLANE_ANGLE_UNIT() SI_UNIT($,.RADIAN.) )");
		string value6 = S.Add("( NAMED_UNIT(*) SI_UNIT($,.STERADIAN.) SOLID_ANGLE_UNIT() )");
		string value7 = S.Add("UNCERTAINTY_MEASURE_WITH_UNIT(LENGTH_MEASURE(1.E-04)," + text4 + ",'distance_accuracy_value','confusion accuracy')");
		string value8 = S.Add($"( GEOMETRIC_REPRESENTATION_CONTEXT(3) GLOBAL_UNCERTAINTY_ASSIGNED_CONTEXT(({value7})) GLOBAL_UNIT_ASSIGNED_CONTEXT(({text4},{value5},{value6})) REPRESENTATION_CONTEXT('Context #1','3D Context with UNIT and UNCERTAINTY') )");
		string text5 = S.Ax2(Vec3.Zero, new Vec3(0.0, 0.0, 1.0), new Vec3(1.0, 0.0, 0.0));
		List<string> second = st.Select((CadStaaf s) => (!(s.Vorm == "buis")) ? Prisma(S, s) : Buis(S, s)).ToList();
		string value9 = S.Add($"ADVANCED_BREP_SHAPE_REPRESENTATION('{Naam(naam)}',({string.Join(",", new string[1] { text5 }.Concat(second))}),{value8})");
		S.Add($"SHAPE_DEFINITION_REPRESENTATION({value4},{value9})");
		string value10 = (tijd ?? DateTime.Now).ToString("yyyy-MM-ddTHH:mm:ss", Inv);
		StringBuilder stringBuilder = new StringBuilder();
		string[] array = new string[7]
		{
			"ISO-10303-21;",
			"HEADER;",
			"FILE_DESCRIPTION(('VakwerkFBD 3D export: staven als volumemodellen'),'2;1');",
			$"FILE_NAME('{Naam(naam)}.step','{value10}',('{Naam(auteur)}'),(''),'VakwerkFBD','VakwerkFBD','');",
			"FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));",
			"ENDSEC;",
			"DATA;"
		};
		foreach (string value11 in array)
		{
			stringBuilder.Append(value11).Append('\n');
		}
		for (int num2 = 0; num2 < S.R.Count; num2++)
		{
			stringBuilder.Append('#').Append(num2 + 1).Append('=')
				.Append(S.R[num2])
				.Append(";\n");
		}
		stringBuilder.Append("ENDSEC;\nEND-ISO-10303-21;\n");
		return stringBuilder.ToString();
	}

	public static Dictionary<string, List<string>> Groepen(IEnumerable<CadStaaf> st)
	{
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>();
		foreach (CadStaaf item in st)
		{
			if (!dictionary.TryGetValue(item.Profiel, out var value))
			{
				value = (dictionary[item.Profiel] = new List<string>());
			}
			value.Add(item.Mem.A + "-" + item.Mem.B);
		}
		return dictionary;
	}

	public static string SwbMacro(IReadOnlyList<CadStaaf> st, string naam = "Vakwerk")
	{
		List<string> list = new List<string>
		{
			"' VakwerkFBD - 3D-schets van de hartlijnen voor SolidWorks Weldments",
			$"' Model: {Naam(naam)}   ({st.Count} staven)",
			"' Uitvoeren: SolidWorks > Extra (Tools) > Macro > Uitvoeren (Run) > kies dit .swb-bestand.",
			"' Daarna: Weldments > Structural Member, kies per groep het profiel en selecteer de lijnen (zie de lijst hieronder).",
			"'"
		};
		foreach (KeyValuePair<string, List<string>> item in Groepen(st))
		{
			string text = string.Join(", ", item.Value);
			list.Add("' " + item.Key + ": " + ((text.Length > 900) ? text.Substring(0, 900) : text));
		}
		list.AddRange(new string[15]
		{
			"", "Dim swApp As Object", "Dim Part As Object", "Dim sm As Object", "", "Sub main()", "    Set swApp = Application.SldWorks", "    Set Part = swApp.NewDocument(swApp.GetUserPreferenceStringValue(8), 0, 0, 0)   ' 8 = standaard onderdeelsjabloon", "    If Part Is Nothing Then", "        MsgBox \"Geen standaard onderdeelsjabloon gevonden (Extra > Opties > Standaardsjablonen).\"",
			"        Exit Sub", "    End If", "    Set sm = Part.SketchManager", "    sm.Insert3DSketch True", "    sm.AddToDB = True"
		});
		foreach (CadStaaf item2 in st)
		{
			Vec3 vec = item2.A * 0.001;
			Vec3 vec2 = (item2.A + item2.L * item2.E) * 0.001;
			list.Add($"    sm.CreateLine {g(vec.X)}, {g(vec.Y)}, {g(vec.Z)}, {g(vec2.X)}, {g(vec2.Y)}, {g(vec2.Z)}   ' {item2.Mem.A}-{item2.Mem.B}");
		}
		list.AddRange(new string[6]
		{
			"    sm.AddToDB = False",
			"    sm.Insert3DSketch True",
			"    Part.ViewZoomtofit2",
			$"    MsgBox \"3D-schets met {st.Count} hartlijnen gemaakt. Gebruik Weldments > Structural Member voor de profielen.\"",
			"End Sub",
			""
		});
		return string.Join("\r\n", list);
		static string g(double x)
		{
			return x.ToString("F6", Inv);
		}
	}

	public static string Schrijf(Truss t, string stepPad)
	{
		List<CadStaaf> list = Staven(t);
		File.WriteAllText(stepPad, StepTekst(list, t.Title), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		string path = Path.ChangeExtension(stepPad, ".swb");
		File.WriteAllText(path, SwbMacro(list, t.Title), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return $"{list.Count} members written.\n\n1. {Path.GetFileName(stepPad)}: open in SolidWorks (File > Open, type STEP). Every member is a separate body " + "(multibody part), from node centre to node centre; they overlap at the nodes.\n2. " + Path.GetFileName(path) + ": Tools > Macro > Run creates a 3D sketch of the centre lines; then use Weldments > Structural Member for real profiles with clean joints.\n\nMembers without a chosen profile are exported as a default box section.";
	}
}
