using System;
using System.Runtime.CompilerServices;
using System.Text;

namespace VakwerkFBD.Core.Model;

public readonly record struct Vec3(double X, double Y, double Z)
{
	public double this[int i] => i switch
	{
		0 => X, 
		1 => Y, 
		2 => Z, 
		_ => throw new IndexOutOfRangeException(), 
	};

	public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

	public static readonly Vec3 Zero = new Vec3(0.0, 0.0, 0.0);

	public Vec3 Normalized()
	{
		double length = Length;
		if (!(length > 1E-12))
		{
			return Zero;
		}
		return new Vec3(X / length, Y / length, Z / length);
	}

	public double Dot(Vec3 o)
	{
		return X * o.X + Y * o.Y + Z * o.Z;
	}

	public Vec3 Cross(Vec3 o)
	{
		return new Vec3(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
	}

	public static Vec3 operator +(Vec3 a, Vec3 b)
	{
		return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
	}

	public static Vec3 operator -(Vec3 a, Vec3 b)
	{
		return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
	}

	public static Vec3 operator *(Vec3 a, double s)
	{
		return new Vec3(a.X * s, a.Y * s, a.Z * s);
	}

	public static Vec3 operator *(double s, Vec3 a)
	{
		return new Vec3(a.X * s, a.Y * s, a.Z * s);
	}

	public static Vec3 operator -(Vec3 a)
	{
		return new Vec3(0.0 - a.X, 0.0 - a.Y, 0.0 - a.Z);
	}

	public override string ToString()
	{
		return $"({X:0.###}; {Y:0.###}; {Z:0.###})";
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("X = ");
		builder.Append(X.ToString());
		builder.Append(", Y = ");
		builder.Append(Y.ToString());
		builder.Append(", Z = ");
		builder.Append(Z.ToString());
		builder.Append(", Length = ");
		builder.Append(Length.ToString());
		return true;
	}
}
