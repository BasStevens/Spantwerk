using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Solver;

public static class TrussSolver
{
	public const double DefaultEA = 210000.0;

	public static TrussResult SolveAuto(Truss t, Func<Member, double>? ea = null)
	{
		if (t.GetDeterminacy().Degree <= 0)
		{
			return SolveEquilibrium(t);
		}
		return SolveStiffness(t, ea);
	}

	private static void CheckSize(Truss t)
	{
		if (t.NodeCount < 2 || t.Members.Count == 0)
		{
			throw new InvalidOperationException("Model too small: at least 2 nodes and 1 member are needed.");
		}
	}

	private static List<(string node, Vec3 dir, string label)> ReactionColumns(Truss t)
	{
		List<(string, Vec3, string)> list = new List<(string, Vec3, string)>();
		foreach (string item in t.SupportsByNode.Keys.OrderBy((string k) => k, StringComparer.Ordinal))
		{
			Vec3[] array = Supports.Directions(t.Dim, t.SupportsByNode[item]);
			foreach (Vec3 vec in array)
			{
				list.Add((item, vec, $"R{"XYZ"[Supports.MainAxis(vec)]}_{item}"));
			}
		}
		return list;
	}

	public static TrussResult SolveEquilibrium(Truss t)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		CheckSize(t);
		Determinacy determinacy = t.GetDeterminacy();
		int dim = t.Dim;
		IReadOnlyList<string> nodeNames = t.NodeNames;
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int i = 0; i < nodeNames.Count; i++)
		{
			dictionary[nodeNames[i]] = i;
		}
		List<(string, Vec3, string)> list = ReactionColumns(t);
		int num = dim * nodeNames.Count;
		int count = t.Members.Count;
		int count2 = list.Count;
		int num2 = count + count2;
		double[,] array = new double[num, num2];
		double[] array2 = new double[num];
		for (int j = 0; j < count; j++)
		{
			Member member = t.Members[j];
			Vec3 vec = t.Unit(member.A, member.B);
			for (int k = 0; k < dim; k++)
			{
				array[dim * dictionary[member.A] + k, j] += vec[k];
				array[dim * dictionary[member.B] + k, j] -= vec[k];
			}
		}
		for (int l = 0; l < count2; l++)
		{
			for (int m = 0; m < dim; m++)
			{
				array[dim * dictionary[list[l].Item1] + m, count + l] += list[l].Item2[m];
			}
		}
		foreach (KeyValuePair<string, Vec3> load in t.Loads)
		{
			for (int n = 0; n < dim; n++)
			{
				array2[dim * dictionary[load.Key] + n] -= load.Value[n];
			}
		}
		int num3 = LinearAlgebra.Rank(array);
		if (num3 < num2)
		{
			throw new InvalidOperationException($"System cannot be solved: rank {num3} < {num2} unknowns.\n{determinacy.Text}.\n" + "Check the supports and whether all nodes are sufficiently connected (triangulated).");
		}
		if (num3 < num)
		{
			throw new InvalidOperationException($"Mechanism: rank {num3} < {num} equilibrium equations.\n{determinacy.Text}.\n" + "The structure is not stable in all directions (too few members or supports, or a node without a member).");
		}
		double[] array3 = LinearAlgebra.Solve(array, array2) ?? throw new InvalidOperationException("Singular system (mechanism).");
		double num4 = 0.0;
		double num5 = 0.0;
		for (int num6 = 0; num6 < num; num6++)
		{
			double num7 = 0.0 - array2[num6];
			for (int num8 = 0; num8 < num2; num8++)
			{
				num7 += array[num6, num8] * array3[num8];
			}
			num4 += num7 * num7;
			num5 += array2[num6] * array2[num6];
		}
		num4 = Math.Sqrt(num4);
		if (num4 > 1E-06 * Math.Max(1.0, Math.Sqrt(num5)))
		{
			throw new InvalidOperationException($"No equilibrium possible (residual {num4:G3} kN).\n{determinacy.Text}.");
		}
		TrussResult trussResult = new TrussResult
		{
			Method = "knopenmethode (evenwicht)",
			Residual = num4,
			Determinacy = determinacy
		};
		for (int num9 = 0; num9 < count; num9++)
		{
			trussResult.Forces[t.Members[num9]] = array3[num9];
		}
		for (int num10 = 0; num10 < count2; num10++)
		{
			trussResult.Reactions.Add(new Reaction(list[num10].Item3, list[num10].Item1, list[num10].Item2, array3[count + num10]));
		}
		trussResult.MillisecondsUsed = stopwatch.Elapsed.TotalMilliseconds;
		return trussResult;
	}

	public static TrussResult SolveStiffness(Truss t, Func<Member, double>? ea = null)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		CheckSize(t);
		if (ea == null)
		{
			ea = (Member _) => 210000.0;
		}
		int dim = t.Dim;
		IReadOnlyList<string> nodeNames = t.NodeNames;
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int num = 0; num < nodeNames.Count; num++)
		{
			dictionary[nodeNames[num]] = num;
		}
		int num2 = dim * nodeNames.Count;
		double[,] array = new double[num2, num2];
		List<(Member, Vec3, double, double)> list = new List<(Member, Vec3, double, double)>();
		foreach (Member member in t.Members)
		{
			Vec3 vec = t.P(member.B) - t.P(member.A);
			if (dim == 2)
			{
				vec = new Vec3(vec.X, vec.Y, 0.0);
			}
			double length = vec.Length;
			if (length < 1E-12)
			{
				throw new InvalidOperationException($"Member {member} has zero length.");
			}
			Vec3 item = vec * (1.0 / length);
			double num3 = ea(member) / length;
			int num4 = dim * dictionary[member.A];
			int num5 = dim * dictionary[member.B];
			for (int num6 = 0; num6 < dim; num6++)
			{
				for (int num7 = 0; num7 < dim; num7++)
				{
					double num8 = num3 * item[num6] * item[num7];
					array[num4 + num6, num4 + num7] += num8;
					array[num5 + num6, num5 + num7] += num8;
					array[num4 + num6, num5 + num7] -= num8;
					array[num5 + num6, num4 + num7] -= num8;
				}
			}
			list.Add((member, item, length, num3));
		}
		double[] array2 = new double[num2];
		foreach (KeyValuePair<string, Vec3> load in t.Loads)
		{
			for (int num9 = 0; num9 < dim; num9++)
			{
				array2[dim * dictionary[load.Key] + num9] += load.Value[num9];
			}
		}
		HashSet<int> vast = new HashSet<int>();
		List<(string, string, Vec3, int, double)> list2 = new List<(string, string, Vec3, int, double)>();
		foreach (string item5 in t.SupportsByNode.Keys.OrderBy((string k) => k, StringComparer.Ordinal))
		{
			Vec3[] array3 = Supports.Directions(dim, t.SupportsByNode[item5]);
			for (int num10 = 0; num10 < array3.Length; num10++)
			{
				Vec3 vec2 = array3[num10];
				int num11 = Supports.MainAxis(vec2);
				int num12 = dim * dictionary[item5] + num11;
				vast.Add(num12);
				double num13 = Math.Sign(vec2[num11]);
				list2.Add(($"R{"XYZ"[num11]}_{item5}", item5, vec2, num12, (num13 == 0.0) ? 1.0 : num13));
			}
		}
		int[] array4 = (from i in Enumerable.Range(0, num2)
			where !vast.Contains(i)
			select i).ToArray();
		double[] array5 = new double[num2];
		if (array4.Length != 0)
		{
			double[,] array6 = new double[array4.Length, array4.Length];
			double[] array7 = new double[array4.Length];
			for (int num14 = 0; num14 < array4.Length; num14++)
			{
				array7[num14] = array2[array4[num14]];
				for (int num15 = 0; num15 < array4.Length; num15++)
				{
					array6[num14, num15] = array[array4[num14], array4[num15]];
				}
			}
			double[] array8 = LinearAlgebra.Solve(array6, array7, 1E-10) ?? throw new InvalidOperationException("Mechanism: the stiffness matrix is singular.\nThe structure is not stable (too few members or supports, or a node without a member).");
			for (int num16 = 0; num16 < array4.Length; num16++)
			{
				array5[array4[num16]] = array8[num16];
			}
		}
		double[] array9 = new double[num2];
		for (int num17 = 0; num17 < num2; num17++)
		{
			double num18 = 0.0 - array2[num17];
			for (int num19 = 0; num19 < num2; num19++)
			{
				num18 += array[num17, num19] * array5[num19];
			}
			array9[num17] = num18;
		}
		TrussResult trussResult = new TrussResult
		{
			Method = "stijfheidsmethode (K u = F)",
			Determinacy = t.GetDeterminacy()
		};
		foreach (var item6 in list2)
		{
			trussResult.Reactions.Add(new Reaction(item6.Item1, item6.Item2, item6.Item3, array9[item6.Item4] * item6.Item5));
		}
		foreach (var item7 in list)
		{
			Member item2 = item7.Item1;
			Vec3 item3 = item7.Item2;
			double item4 = item7.Item3;
			int num20 = dim * dictionary[item2.A];
			int num21 = dim * dictionary[item2.B];
			double num22 = 0.0;
			for (int num23 = 0; num23 < dim; num23++)
			{
				num22 += item3[num23] * (array5[num21 + num23] - array5[num20 + num23]);
			}
			trussResult.Forces[item2] = ea(item2) / item4 * num22;
		}
		double num24 = 0.0;
		int[] array10 = array4;
		foreach (int num25 in array10)
		{
			num24 += array9[num25] * array9[num25];
		}
		trussResult.Residual = Math.Sqrt(num24);
		trussResult.Displacements = new Dictionary<string, Vec3>();
		foreach (string item8 in nodeNames)
		{
			int num26 = dim * dictionary[item8];
			trussResult.Displacements[item8] = ((dim == 2) ? new Vec3(array5[num26], array5[num26 + 1], 0.0) : new Vec3(array5[num26], array5[num26 + 1], array5[num26 + 2]));
		}
		trussResult.MillisecondsUsed = stopwatch.Elapsed.TotalMilliseconds;
		return trussResult;
	}
}
