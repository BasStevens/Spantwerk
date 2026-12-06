using System;
using System.Collections.Generic;

namespace VakwerkFBD.Core.Model;

public static class Supports
{
	public static readonly IReadOnlyDictionary<string, Vec3[]> Dirs2D = new Dictionary<string, Vec3[]>
	{
		["scharnier"] = new Vec3[2]
		{
			new Vec3(1.0, 0.0, 0.0),
			new Vec3(0.0, 1.0, 0.0)
		},
		["rol-horizontaal"] = new Vec3[1]
		{
			new Vec3(0.0, 1.0, 0.0)
		},
		["rol-verticaal"] = new Vec3[1]
		{
			new Vec3(1.0, 0.0, 0.0)
		}
	};

	public static readonly IReadOnlyDictionary<string, Vec3[]> Dirs3D = new Dictionary<string, Vec3[]>
	{
		["kogel"] = new Vec3[3]
		{
			new Vec3(1.0, 0.0, 0.0),
			new Vec3(0.0, 1.0, 0.0),
			new Vec3(0.0, 0.0, 1.0)
		},
		["rol-vlak"] = new Vec3[1]
		{
			new Vec3(0.0, 0.0, 1.0)
		},
		["rol-lijn-X"] = new Vec3[2]
		{
			new Vec3(0.0, 1.0, 0.0),
			new Vec3(0.0, 0.0, 1.0)
		},
		["rol-lijn-Y"] = new Vec3[2]
		{
			new Vec3(1.0, 0.0, 0.0),
			new Vec3(0.0, 0.0, 1.0)
		},
		["rol-lijn-Z"] = new Vec3[2]
		{
			new Vec3(1.0, 0.0, 0.0),
			new Vec3(0.0, 1.0, 0.0)
		}
	};

	public static IReadOnlyDictionary<string, Vec3[]> Table(int dim)
	{
		if (dim != 2)
		{
			return Dirs3D;
		}
		return Dirs2D;
	}

	public static Vec3[] Directions(int dim, string type)
	{
		if (!Table(dim).TryGetValue(type, out Vec3[] value))
		{
			return Array.Empty<Vec3>();
		}
		return value;
	}

	public static int MainAxis(Vec3 d)
	{
		double num = Math.Abs(d.X);
		double num2 = Math.Abs(d.Y);
		double num3 = Math.Abs(d.Z);
		if (num >= num2 && num >= num3)
		{
			return 0;
		}
		if (!(num2 >= num3))
		{
			return 2;
		}
		return 1;
	}
}
