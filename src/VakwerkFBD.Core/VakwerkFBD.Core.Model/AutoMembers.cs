using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Project;

namespace VakwerkFBD.Core.Model;

public static class AutoMembers
{
	public record Outcome(int Added, bool Stable, string Text);

	public static List<(string a, string b)> Candidates(Truss t)
	{
		List<string> list = t.NodeNames.ToList();
		HashSet<(string, string)> hashSet = new HashSet<(string, string)>();
		if (t.Dim == 2 && list.Count >= 3)
		{
			foreach (var (index, index2) in Delaunay(list.Select((string n) => (X: t.P(n).X, Y: t.P(n).Y)).ToList()))
			{
				hashSet.Add(Order(list[index], list[index2]));
			}
		}
		else
		{
			foreach (string a in list)
			{
				foreach (string item in (from b in list
					where b != a
					orderby t.Length(a, b)
					select b).Take(6))
				{
					hashSet.Add(Order(a, item));
				}
			}
		}
		return (from p in hashSet
			where Allowed(t, p.Item1, p.Item2)
			orderby t.Length(p.Item1, p.Item2)
			select p).ToList();
	}

	private static (string, string) Order(string a, string b)
	{
		if (string.CompareOrdinal(a, b) >= 0)
		{
			return (b, a);
		}
		return (a, b);
	}

	public static bool Allowed(Truss t, string a, string b)
	{
		if (t.FindMember(a, b).HasValue || t.Length(a, b) < 1E-09)
		{
			return false;
		}
		(double, double) tuple = P(a);
		(double, double) tuple2 = P(b);
		Requirements eisen = t.Eisen;
		if (eisen != null)
		{
			foreach (FreeSpace vrijeRuimte in eisen.VrijeRuimtes)
			{
				if (Requirements.SegmentInRect(tuple, tuple2, vrijeRuimte.X0 + 0.003, vrijeRuimte.X1 - 0.003, vrijeRuimte.Y0 + ((vrijeRuimte.Y0 > -1E-09) ? 0.003 : (-1.0)), vrijeRuimte.Y1 - 0.003) > 1E-06)
				{
					return false;
				}
			}
			foreach (CircleSpace cirkel in eisen.Cirkels)
			{
				if (Requirements.SegmentPointDistance(tuple, tuple2, (x: cirkel.X, y: cirkel.Y)) < cirkel.D / 2.0 + 0.003)
				{
					return false;
				}
			}
		}
		if (t.Dim == 2)
		{
			foreach (string nodeName in t.NodeNames)
			{
				if (nodeName != a && nodeName != b && Requirements.SegmentPointDistance(tuple, tuple2, P(nodeName)) < 0.0001)
				{
					return false;
				}
			}
			foreach (Member member in t.Members)
			{
				if (!member.Has(a) && !member.Has(b) && Cross(tuple, tuple2, P(member.A), P(member.B)))
				{
					return false;
				}
			}
		}
		return true;
		(double x, double y) P(string n)
		{
			if (t.Dim != 3)
			{
				return (x: t.P(n).X, y: t.P(n).Y);
			}
			return (x: t.P(n).X, y: t.P(n).Z);
		}
	}

	private static bool Cross((double x, double y) p1, (double x, double y) p2, (double x, double y) p3, (double x, double y) p4)
	{
		double num = O(p3, p4, p1);
		double num2 = O(p3, p4, p2);
		double num3 = O(p1, p2, p3);
		double num4 = O(p1, p2, p4);
		if ((num > 1E-12 && num2 < -1E-12) || (num < -1E-12 && num2 > 1E-12))
		{
			if (!(num3 > 1E-12) || !(num4 < -1E-12))
			{
				if (num3 < -1E-12)
				{
					return num4 > 1E-12;
				}
				return false;
			}
			return true;
		}
		return false;
		static double O((double x, double y) a, (double x, double y) b, (double x, double y) c)
		{
			return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
		}
	}

	public static Outcome Apply(Truss t, bool minimal)
	{
		int d = t.Dim;
		int N = d * t.NodeCount;
		Dictionary<string, int> idx = t.NodeNames.Select((string n, int i) => (n: n, i: i)).ToDictionary(((string n, int i) x) => x.n, ((string n, int i) x) => x.i);
		List<double[]> basis = new List<double[]>();
		foreach (Member member in t.Members)
		{
			Probeer(Staaf(member.A, member.B));
		}
		foreach (KeyValuePair<string, string> item in t.SupportsByNode)
		{
			Vec3[] array = Supports.Directions(d, item.Value);
			for (int num = 0; num < array.Length; num++)
			{
				Vec3 vec = array[num];
				double[] array2 = new double[N];
				for (int num2 = 0; num2 < d; num2++)
				{
					array2[d * idx[item.Key] + num2] = vec[num2];
				}
				Probeer(array2);
			}
		}
		int num3 = 0;
		foreach (var (a, b) in Candidates(t))
		{
			if (minimal && basis.Count >= N)
			{
				break;
			}
			if (Allowed(t, a, b))
			{
				bool flag = Probeer(Staaf(a, b));
				if ((!minimal || flag) && t.AddMember(a, b))
				{
					num3++;
				}
			}
		}
		bool flag2 = basis.Count >= N;
		string text = $"{num3} member(s) added. " + (flag2 ? "The truss is stable." : "Not yet stable: add nodes, supports or members.");
		return new Outcome(num3, flag2, text);
		bool Probeer(double[] c)
		{
			double[] array3 = (double[])c.Clone();
			for (int i = 0; i < 2; i++)
			{
				foreach (double[] item2 in basis)
				{
					double num4 = 0.0;
					for (int j = 0; j < N; j++)
					{
						num4 += item2[j] * array3[j];
					}
					if (num4 != 0.0)
					{
						for (int k = 0; k < N; k++)
						{
							array3[k] -= item2[k] * num4;
						}
					}
				}
			}
			double num5 = Math.Sqrt(array3.Sum((double v) => v * v));
			double val = Math.Sqrt(c.Sum((double v) => v * v));
			if (num5 <= 1E-07 * Math.Max(1.0, val))
			{
				return false;
			}
			for (int num6 = 0; num6 < N; num6++)
			{
				array3[num6] /= num5;
			}
			basis.Add(array3);
			return true;
		}
		double[] Staaf(string text2, string text3)
		{
			double[] array3 = new double[N];
			Vec3 vec2 = t.Unit(text2, text3);
			for (int i = 0; i < d; i++)
			{
				array3[d * idx[text2] + i] = vec2[i];
				array3[d * idx[text3] + i] = 0.0 - vec2[i];
			}
			return array3;
		}
	}

	public static HashSet<(int, int)> Delaunay(List<(double x, double y)> pts)
	{
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		int count = pts.Count;
		if (count < 2)
		{
			return hashSet;
		}
		double num = pts.Min(((double x, double y) p) => p.x);
		double num2 = pts.Max(((double x, double y) p) => p.x);
		double num3 = pts.Min(((double x, double y) p) => p.y);
		double num4 = pts.Max(((double x, double y) p) => p.y);
		double num5 = Math.Max(Math.Max(num2 - num, num4 - num3), 1E-06) * 20.0;
		double num6 = (num + num2) / 2.0;
		double num7 = (num3 + num4) / 2.0;
		List<(double x, double y)> all = new List<(double, double)>(pts)
		{
			(num6 - num5, num7 - num5),
			(num6, num7 + num5),
			(num6 + num5, num7 - num5)
		};
		List<(int, int, int)> list = new List<(int, int, int)> { (count, count + 1, count + 2) };
		int i;
		for (i = 0; i < count; i++)
		{
			List<(int a, int b, int c)> slecht = list.Where(((int a, int b, int c) tr) => InCirc(tr, all[i])).ToList();
			Dictionary<(int, int), int> dictionary = new Dictionary<(int, int), int>();
			foreach (var item9 in slecht)
			{
				(int, int)[] array = new (int, int)[3]
				{
					(item9.a, item9.b),
					(item9.b, item9.c),
					(item9.c, item9.a)
				};
				for (int num8 = 0; num8 < array.Length; num8++)
				{
					(int, int) tuple = array[num8];
					int item = tuple.Item1;
					int item2 = tuple.Item2;
					(int, int) key = ((item < item2) ? (item, item2) : (item2, item));
					dictionary[key] = ((!dictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
				}
			}
			list.RemoveAll(((int a, int b, int c) tr) => slecht.Contains(tr));
			foreach (KeyValuePair<(int, int), int> item10 in dictionary.Where((KeyValuePair<(int, int), int> kv) => kv.Value == 1))
			{
				list.Add((item10.Key.Item1, item10.Key.Item2, i));
			}
		}
		foreach (var item11 in list)
		{
			(int, int)[] array = new (int, int)[3]
			{
				(item11.Item1, item11.Item2),
				(item11.Item2, item11.Item3),
				(item11.Item3, item11.Item1)
			};
			for (int num8 = 0; num8 < array.Length; num8++)
			{
				var (num9, num10) = array[num8];
				if (num9 < count && num10 < count)
				{
					hashSet.Add((num9 < num10) ? (num9, num10) : (num10, num9));
				}
			}
		}
		if (hashSet.Count == 0)
		{
			List<int> list2 = (from index in Enumerable.Range(0, count)
				orderby pts[index].x, pts[index].y
				select index).ToList();
			for (int num11 = 0; num11 + 1 < count; num11++)
			{
				hashSet.Add((list2[num11] < list2[num11 + 1]) ? (list2[num11], list2[num11 + 1]) : (list2[num11 + 1], list2[num11]));
			}
		}
		return hashSet;
		bool InCirc((int a, int b, int c) tr, (double x, double y) p)
		{
			(double x, double y) tuple3 = all[tr.a];
			double item3 = tuple3.x;
			double item4 = tuple3.y;
			(double x, double y) tuple4 = all[tr.b];
			double item5 = tuple4.x;
			double item6 = tuple4.y;
			(double x, double y) tuple5 = all[tr.c];
			double item7 = tuple5.x;
			double item8 = tuple5.y;
			double num12 = 2.0 * (item3 * (item6 - item8) + item5 * (item8 - item4) + item7 * (item4 - item6));
			if (Math.Abs(num12) < 1E-18)
			{
				return false;
			}
			double num13 = ((item3 * item3 + item4 * item4) * (item6 - item8) + (item5 * item5 + item6 * item6) * (item8 - item4) + (item7 * item7 + item8 * item8) * (item4 - item6)) / num12;
			double num14 = ((item3 * item3 + item4 * item4) * (item7 - item5) + (item5 * item5 + item6 * item6) * (item3 - item7) + (item7 * item7 + item8 * item8) * (item5 - item3)) / num12;
			double num15 = (item3 - num13) * (item3 - num13) + (item4 - num14) * (item4 - num14);
			return (p.x - num13) * (p.x - num13) + (p.y - num14) * (p.y - num14) < num15 * 0.999999999999;
		}
	}
}
