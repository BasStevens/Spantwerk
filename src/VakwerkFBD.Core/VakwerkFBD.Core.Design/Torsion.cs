using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Design;

public static class Torsion
{
	private static List<(string a, string b)> Paren(Truss t)
	{
		List<(string, string)> list = new List<(string, string)>();
		new HashSet<string>();
		foreach (IGrouping<(double, double), string> item in from n in t.Loads.Keys.Where(t.HasNode)
			group n by (Math.Round(t.P(n).X, 6), Math.Round(t.P(n).Z, 6)))
		{
			List<string> list2 = item.OrderBy((string n) => t.P(n).Y).ToList();
			if (list2.Count >= 2)
			{
				list.Add((list2[0], list2[list2.Count - 1]));
			}
		}
		return list;
	}

	public static bool Possible(Truss t)
	{
		if (t.Dim == 3)
		{
			return Paren(t).Count > 0;
		}
		return false;
	}

	public static Truss Apply(Truss t, double eMm)
	{
		Truss truss = t.Clone();
		if (truss.Dim != 3)
		{
			return truss;
		}
		double num = eMm / 1000.0;
		foreach (var item3 in Paren(truss))
		{
			string item = item3.a;
			string item2 = item3.b;
			Vec3 vec = truss.Loads[item];
			Vec3 vec2 = truss.Loads[item2];
			Vec3 vec3 = vec + vec2;
			double num2 = Math.Abs(truss.P(item2).Y - truss.P(item).Y);
			if (!(num2 < 1E-09))
			{
				double num3 = num / num2;
				truss.Loads[item] = vec3 * (0.5 - num3);
				truss.Loads[item2] = vec3 * (0.5 + num3);
			}
		}
		return truss;
	}

	public static double Moment(Truss t, double eMm)
	{
		return t.Loads.Values.Sum((Vec3 v) => v.Length) * 1000.0 * eMm / 1000.0;
	}
}
