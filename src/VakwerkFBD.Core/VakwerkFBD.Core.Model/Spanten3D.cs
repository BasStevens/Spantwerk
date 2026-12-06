using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VakwerkFBD.Core.Model;

public static class Spanten3D
{
	public static List<double> ParseStappen(string tekst, int aantal)
	{
		string text = tekst.Trim();
		List<string> list = (from x in text.Contains(';') ? text.Split(';') : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
			select x.Trim() into x
			where x.Length > 0
			select x).ToList();
		List<double> list2 = new List<double>();
		foreach (string item in list)
		{
			if (!double.TryParse(item.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				throw new ArgumentException("Distances unreadable: use for example 4 or 4; 4.5; 4.");
			}
			list2.Add(result);
		}
		if (list2.Count == 0 || list2.Any((double x) => x <= 0.0))
		{
			throw new ArgumentException("Distances between trusses must be greater than 0.");
		}
		if (list2.Count == 1)
		{
			list2 = Enumerable.Repeat(list2[0], aantal - 1).ToList();
		}
		if (list2.Count != aantal - 1)
		{
			throw new ArgumentException($"Give 1 distance or {aantal - 1} distances separated by ';'.");
		}
		return list2;
	}

	public static (List<string> boven, List<string> onder) BovenOnder(Truss t2, double tol = 1E-06)
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		foreach (KeyValuePair<string, Vec3> node in t2.Nodes)
		{
			double x = node.Value.X;
			double y = node.Value.Y;
			bool flag = false;
			bool flag2 = false;
			foreach (Member member in t2.Members)
			{
				double x2 = t2.P(member.A).X;
				double x3 = t2.P(member.B).X;
				if (Math.Min(x2, x3) - tol <= x && x <= Math.Max(x2, x3) + tol)
				{
					if (ZOp(member, x, hoog: true) > y + tol)
					{
						flag = true;
					}
					if (ZOp(member, x, hoog: false) < y - tol)
					{
						flag2 = true;
					}
				}
			}
			if (!flag)
			{
				list.Add(node.Key);
			}
			if (!flag2)
			{
				list2.Add(node.Key);
			}
		}
		return (boven: Sorteer(list), onder: Sorteer(list2));
		List<string> Sorteer(List<string> l)
		{
			return (from n in l
				orderby t2.P(n).X, t2.P(n).Y
				select n).ToList();
		}
		double ZOp(Member m, double num, bool hoog)
		{
			Vec3 vec = t2.P(m.A);
			Vec3 vec2 = t2.P(m.B);
			if (Math.Abs(vec2.X - vec.X) < tol)
			{
				if (!hoog)
				{
					return Math.Min(vec.Y, vec2.Y);
				}
				return Math.Max(vec.Y, vec2.Y);
			}
			return vec.Y + (vec2.Y - vec.Y) * (num - vec.X) / (vec2.X - vec.X);
		}
	}

	private static string Naam(string nm, int k)
	{
		if (k != 0)
		{
			return $"{nm}_{k}";
		}
		return nm;
	}

	public static (Truss model, Spanten3DInfo info) Maak(Truss t2, int aantal, IList<double> stappen, bool verband = true)
	{
		if (t2.Dim != 2)
		{
			throw new ArgumentException("Only a 2D truss can be converted to 3D.");
		}
		if (aantal < 2)
		{
			throw new ArgumentException("Number of trusses must be at least 2.");
		}
		if (stappen.Count != aantal - 1)
		{
			throw new ArgumentException("Number of distances must be number of trusses - 1.");
		}
		(List<string> boven, List<string> onder) tuple = BovenOnder(t2);
		List<string> item = tuple.boven;
		List<string> item2 = tuple.onder;
		List<double> list = new List<double> { 0.0 };
		foreach (double item6 in stappen)
		{
			list.Add(list[list.Count - 1] + item6);
		}
		Truss truss = new Truss(3)
		{
			Title = $"{t2.Title} x{aantal} (3D)",
			ForceUnit = t2.ForceUnit,
			Eisen = t2.Eisen?.Clone()
		};
		for (int i = 0; i < aantal; i++)
		{
			foreach (KeyValuePair<string, Vec3> node in t2.Nodes)
			{
				truss.AddNode(Naam(node.Key, i), node.Value.X, list[i], node.Value.Y);
			}
			foreach (Member member in t2.Members)
			{
				truss.AddMember(Naam(member.A, i), Naam(member.B, i));
			}
			foreach (KeyValuePair<string, Vec3> load in t2.Loads)
			{
				truss.AddLoad(Naam(load.Key, i), load.Value.X, 0.0, load.Value.Y);
			}
		}
		List<string> list2 = t2.SupportsByNode.Keys.OrderBy((string n) => t2.P(n).X).ToList();
		for (int num = 0; num < aantal; num++)
		{
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				string type;
				if (num > 0)
				{
					type = "rol-vlak";
				}
				else if (num2 != 0)
				{
					type = ((num2 == list2.Count - 1) ? "rol-lijn-X" : "rol-vlak");
				}
				else
				{
					type = "kogel";
				}
				truss.AddSupport(Naam(list2[num2], num), type);
			}
		}
		if (!verband)
		{
			return (model: truss, info: new Spanten3DInfo(0, 0, Stabiel: false, "Only the trusses were placed; add purlins and bracing yourself."));
		}
		HashSet<string> bovenSet = new HashSet<string>(item);
		HashSet<string> onderSet = new HashSet<string>(item2);
		List<Member> list3 = t2.Members.Where((Member m) => (!bovenSet.Contains(m.A) || !bovenSet.Contains(m.B)) && (!onderSet.Contains(m.A) || !onderSet.Contains(m.B))).ToList();
		List<int> list4 = Enumerable.Range(0, aantal - 1).ToList();
		List<int> list5 = list4.OrderBy((int k) => Math.Min(k, aantal - 2 - k)).ToList();
		List<(string, string, string)> list6 = new List<(string, string, string)>();
		foreach (int item7 in list4)
		{
			foreach (string item8 in item)
			{
				list6.Add(("gording", Naam(item8, item7), Naam(item8, item7 + 1)));
			}
		}
		foreach (int item9 in list4)
		{
			foreach (string item10 in item2)
			{
				if (!bovenSet.Contains(item10))
				{
					list6.Add(("gording", Naam(item10, item9), Naam(item10, item9 + 1)));
				}
			}
		}
		List<string>[] array = new List<string>[2] { item, item2 };
		foreach (List<string> list7 in array)
		{
			foreach (int item11 in list5)
			{
				for (int num4 = 0; num4 + 1 < list7.Count; num4++)
				{
					list6.Add(("verband", Naam(list7[num4], item11), Naam(list7[num4 + 1], item11 + 1)));
					list6.Add(("verband", Naam(list7[num4 + 1], item11), Naam(list7[num4], item11 + 1)));
				}
			}
		}
		foreach (int item12 in list5)
		{
			foreach (Member item13 in list3)
			{
				list6.Add(("verband", Naam(item13.A, item12), Naam(item13.B, item12 + 1)));
				list6.Add(("verband", Naam(item13.B, item12), Naam(item13.A, item12 + 1)));
			}
		}
		(int gordingen, int verband, bool volledig) tuple2 = VulAanTotBepaald(truss, list6);
		int item3 = tuple2.gordingen;
		int item4 = tuple2.verband;
		bool item5 = tuple2.volledig;
		Determinacy determinacy = truss.GetDeterminacy();
		bool flag = (determinacy.Degree == 0) & item5;
		string text = $"{aantal} trusses, {item3} purlins, {item4} bracing members. {determinacy.Text}.";
		if (!flag)
		{
			text += " Not all nodes could be stabilised: add bracing yourself.";
		}
		return (model: truss, info: new Spanten3DInfo(item3, item4, flag, text));
	}

	public static (int gordingen, int verband, bool volledig) VulAanTotBepaald(Truss t, IEnumerable<(string soort, string a, string b)> kandidaten)
	{
		Dictionary<string, int> idx = new Dictionary<string, int>();
		for (int i = 0; i < t.NodeNames.Count; i++)
		{
			idx[t.NodeNames[i]] = i;
		}
		int N = 3 * t.NodeCount;
		List<double[]> basis = new List<double[]>();
		foreach (Member member in t.Members)
		{
			Probeer(Staaf(member.A, member.B));
		}
		foreach (KeyValuePair<string, string> item in t.SupportsByNode)
		{
			Vec3[] array = Supports.Directions(3, item.Value);
			for (int j = 0; j < array.Length; j++)
			{
				Vec3 vec = array[j];
				double[] array2 = new double[N];
				for (int k = 0; k < 3; k++)
				{
					array2[3 * idx[item.Key] + k] = vec[k];
				}
				Probeer(array2);
			}
		}
		int num = 0;
		int num2 = 0;
		foreach (var (text, text2, text3) in kandidaten)
		{
			if (basis.Count >= N)
			{
				break;
			}
			if (t.HasNode(text2) && t.HasNode(text3) && !(t.Length(text2, text3) < 1E-09) && Probeer(Staaf(text2, text3)) && t.AddMember(text2, text3))
			{
				if (text == "gording")
				{
					num++;
				}
				else
				{
					num2++;
				}
			}
		}
		return (gordingen: num, verband: num2, volledig: basis.Count >= N);
		static double Norm(double[] x)
		{
			return Math.Sqrt(x.Sum((double v) => v * v));
		}
		bool Probeer(double[] c)
		{
			double[] array3 = (double[])c.Clone();
			for (int l = 0; l < 2; l++)
			{
				foreach (double[] item2 in basis)
				{
					double num3 = 0.0;
					for (int m = 0; m < N; m++)
					{
						num3 += item2[m] * array3[m];
					}
					if (num3 != 0.0)
					{
						for (int n = 0; n < N; n++)
						{
							array3[n] -= item2[n] * num3;
						}
					}
				}
			}
			double num4 = Norm(array3);
			if (num4 > 1E-07 * Math.Max(1.0, Norm(c)))
			{
				for (int num5 = 0; num5 < N; num5++)
				{
					array3[num5] /= num4;
				}
				basis.Add(array3);
				return true;
			}
			return false;
		}
		double[] Staaf(string a, string b)
		{
			double[] array3 = new double[N];
			Vec3 vec2 = t.Unit(a, b);
			for (int l = 0; l < 3; l++)
			{
				array3[3 * idx[a] + l] = vec2[l];
				array3[3 * idx[b] + l] = 0.0 - vec2[l];
			}
			return array3;
		}
	}
}
