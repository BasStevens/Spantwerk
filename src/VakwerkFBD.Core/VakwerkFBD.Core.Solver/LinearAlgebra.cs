using System;

namespace VakwerkFBD.Core.Solver;

public static class LinearAlgebra
{
	public static int Rank(double[,] a, double tol = 1E-09)
	{
		int length = a.GetLength(0);
		int length2 = a.GetLength(1);
		double[,] array = (double[,])a.Clone();
		double num = 1.0;
		double[,] array2 = array;
		foreach (double value in array2)
		{
			num = Math.Max(num, Math.Abs(value));
		}
		double num2 = tol * num;
		int k = 0;
		bool[] array3 = new bool[length2];
		bool[] array4 = new bool[length];
		for (; k < Math.Min(length, length2); k++)
		{
			int num3 = -1;
			int num4 = -1;
			double num5 = num2;
			for (int l = 0; l < length; l++)
			{
				if (array4[l])
				{
					continue;
				}
				for (int m = 0; m < length2; m++)
				{
					if (!array3[m])
					{
						double num6 = Math.Abs(array[l, m]);
						if (num6 > num5)
						{
							num5 = num6;
							num3 = l;
							num4 = m;
						}
					}
				}
			}
			if (num3 < 0)
			{
				break;
			}
			array4[num3] = true;
			array3[num4] = true;
			for (int n = 0; n < length; n++)
			{
				if (array4[n])
				{
					continue;
				}
				double num7 = array[n, num4] / array[num3, num4];
				if (num7 != 0.0)
				{
					for (int num8 = 0; num8 < length2; num8++)
					{
						array[n, num8] -= num7 * array[num3, num8];
					}
				}
			}
		}
		return k;
	}

	public static double[]? Solve(double[,] a, double[] b, double tol = 1E-12)
	{
		int length = a.GetLength(0);
		if (a.GetLength(1) != length || b.Length != length)
		{
			throw new ArgumentException("Matrix moet vierkant zijn.");
		}
		double[,] array = (double[,])a.Clone();
		double[] array2 = (double[])b.Clone();
		double num = 0.0;
		double[,] array3 = array;
		foreach (double value in array3)
		{
			num = Math.Max(num, Math.Abs(value));
		}
		if (num == 0.0)
		{
			if (length != 0)
			{
				return null;
			}
			return Array.Empty<double>();
		}
		double num2 = tol * num;
		for (int k = 0; k < length; k++)
		{
			int num3 = k;
			double num4 = Math.Abs(array[k, k]);
			for (int l = k + 1; l < length; l++)
			{
				double num5 = Math.Abs(array[l, k]);
				if (num5 > num4)
				{
					num4 = num5;
					num3 = l;
				}
			}
			if (num4 <= num2)
			{
				return null;
			}
			if (num3 != k)
			{
				for (int m = 0; m < length; m++)
				{
					(array[k, m], array[num3, m]) = (array[num3, m], array[k, m]);
				}
				(array2[k], array2[num3]) = (array2[num3], array2[k]);
			}
			for (int n = k + 1; n < length; n++)
			{
				double num8 = array[n, k] / array[k, k];
				if (num8 != 0.0)
				{
					array[n, k] = 0.0;
					for (int num9 = k + 1; num9 < length; num9++)
					{
						array[n, num9] -= num8 * array[k, num9];
					}
					array2[n] -= num8 * array2[k];
				}
			}
		}
		for (int num10 = length - 1; num10 >= 0; num10--)
		{
			double num11 = array2[num10];
			for (int num12 = num10 + 1; num12 < length; num12++)
			{
				num11 -= array[num10, num12] * array2[num12];
			}
			array2[num10] = num11 / array[num10, num10];
		}
		return array2;
	}
}
