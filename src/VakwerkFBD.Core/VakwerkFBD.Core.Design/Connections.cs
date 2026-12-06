using System;
using System.Linq;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public static class Connections
{
	public static double StressArea(int d)
	{
		return d switch
		{
			3 => 5.03, 
			4 => 8.78, 
			5 => 14.2, 
			6 => 20.1, 
			8 => 36.6, 
			10 => 58.0, 
			12 => 84.3, 
			_ => 0.58 * (double)d * (double)d, 
		};
	}

	public static double BoltSetMass(int d)
	{
		return d switch
		{
			3 => 0.0015, 
			4 => 0.0028, 
			5 => 0.0048, 
			6 => 0.008, 
			8 => 0.018, 
			_ => 0.00012 * (double)d * (double)d * (double)d / 1.0 / 1.0, 
		};
	}

	public static ConnectionCheck EndCapacity(Profiel p, Materiaal mat, ConnectionSettings s)
	{
		int boltDiameter = s.BoltDiameter;
		double num = (double)boltDiameter + s.HoleClearance;
		int num2 = ((p.Pieces < 2) ? 1 : 2);
		double num3 = 0.6 * s.BoltFub * StressArea(boltDiameter) / 1.25;
		double num4 = Math.Min(Math.Min(s.EndDistance / (3.0 * num), s.BoltFub / Math.Max(mat.Fu, 1.0)), 1.0);
		double num5 = 2.5 * num4 * mat.Fu * (double)boltDiameter * p.T / 1.25 * (double)Math.Max(1, p.Pieces);
		int num6 = Math.Max(1, s.BoltsPerEnd);
		double num7 = (double)num6 * num3 * (double)num2 / 1000.0;
		double num8 = (double)num6 * num5 / 1000.0;
		if (!(num7 < num8))
		{
			return new ConnectionCheck(num8, "bearing", num7, num8);
		}
		return new ConnectionCheck(num7, "bolt shear", num7, num8);
	}

	public static double Mass(Truss t, ConnectionSettings s, double gussetDensity)
	{
		if (!s.IncludeMass)
		{
			return 0.0;
		}
		double num = 2.0 * (double)t.Members.Count * (double)s.BoltsPerEnd * BoltSetMass(s.BoltDiameter);
		double num2 = 0.0;
		foreach (string n in t.NodeNames)
		{
			int num3 = Enumerable.Count(t.Members, (Member m) => m.Has(n));
			if (num3 >= 3)
			{
				num2 += (double)num3 * s.GussetAreaPerEnd * s.GussetThickness * 1E-09 * gussetDensity;
			}
		}
		return num + num2;
	}
}
