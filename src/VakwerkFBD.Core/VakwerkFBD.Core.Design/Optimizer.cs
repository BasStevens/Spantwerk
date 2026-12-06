using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Solver;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public static class Optimizer
{
	public static Materiaal Steel => Materialen.Get("Staal DC01 (project)");

	public static Materiaal Aluminium => Materialen.Get("Aluminium 1050A-H14 (project)");

	private static IEnumerable<double> Range(double a, double b, double st)
	{
		for (double x = a; x <= b + 1E-09; x += st)
		{
			yield return Math.Round(x, 3);
		}
	}

	public static List<Candidate> Candidates(OptimizerSettings o, double? steelT = null, double? aluT = null)
	{
		List<(Materiaal, double)> list = new List<(Materiaal, double)>();
		double num = steelT ?? ((o.SteelThicknesses.Length != 0) ? o.SteelThicknesses[0] : o.Thickness);
		double num2 = aluT ?? ((o.AluThicknesses.Length != 0) ? o.AluThicknesses[0] : o.Thickness);
		if (o.UseSteel && num > 0.0)
		{
			list.Add((Steel, num));
		}
		if (o.UseAluminium && num2 > 0.0)
		{
			list.Add((Aluminium, num2));
		}
		List<Candidate> list2 = new List<Candidate>();
		foreach (var item3 in list)
		{
			Materiaal item = item3.Item1;
			double item2 = item3.Item2;
			List<double> list3 = Range(Math.Max(o.MinSize, 4.0 * item2), o.MaxSize, Math.Max(o.Step, 1.0)).ToList();
			double sheetW = o.Sheets.For(item.IsAlu).W;
			List<Profiel> list4 = new List<Profiel>();
			foreach (double h in list3)
			{
				if (o.Shapes.Contains("strip"))
				{
					list4.Add(Profielen.Maak("strip", h, h, item2, item));
				}
				if (o.Shapes.Contains("hoek"))
				{
					list4.Add(Profielen.Maak("hoek", h, h, item2, item));
				}
				if (o.Shapes.Contains("2L") && h <= 45.0)
				{
					list4.Add(Profielen.Maak("2L", h, h, item2, item));
				}
				foreach (double item4 in list3.Where((double b) => b <= h))
				{
					if (o.Shapes.Contains("koker") && h > 2.0 * item2 + 2.0 && item4 > 2.0 * item2 + 2.0)
					{
						list4.Add(Profielen.Maak("koker", h, item4, item2, item));
					}
					if (o.Shapes.Contains("U") && item4 <= 35.0)
					{
						list4.Add(Profielen.Maak("U", h, item4, item2, item));
					}
					if (o.Shapes.Contains("2U") && item4 <= 30.0 && h <= 50.0)
					{
						list4.Add(Profielen.Maak("2U", h, item4, item2, item));
					}
				}
			}
			foreach (Profiel item5 in from p in list4
				where p.Strook <= sheetW + 1E-09
				group p by p.Naam into g
				select g.First())
			{
				list2.Add(new Candidate(item5, item, item5.A * 1E-06 * item.Rho));
			}
		}
		return list2.OrderBy((Candidate c) => c.MassPerM).ThenBy((Candidate c) => c.Profile.Naam, StringComparer.Ordinal).ToList();
	}

	public static bool Fits(Candidate c, double N, double L, AnalysisSettings a, double maxUtil)
	{
		Gat gat = StaafToets.GatStandaard(c.Material);
		ToetsResultaat toetsResultaat = StaafToets.Toets(c.Profile, c.Material, N * a.SafetyFactor, L, a.Beta, gat, a.Connections.BoltsPerEnd, a.Connections.BoltDiameter);
		if (!(toetsResultaat.Util <= maxUtil) || !toetsResultaat.LamOk || !toetsResultaat.Toegestaan)
		{
			return false;
		}
		if (!a.CheckConnections)
		{
			return true;
		}
		ConnectionCheck connectionCheck = Connections.EndCapacity(c.Profile, c.Material, a.Connections);
		return Math.Abs(N) * a.SafetyFactor <= maxUtil * connectionCheck.Capacity;
	}

	private static Dictionary<Member, double> DesignForces(Truss t, Materiaal fallback, AnalysisSettings a)
	{
		Func<Member, double> ea = DesignCheck.EA(t, fallback);
		Dictionary<Member, double> dictionary = DesignCheck.Solve(t, ea).Forces.ToDictionary((KeyValuePair<Member, double> kv) => kv.Key, (KeyValuePair<Member, double> kv) => kv.Value * a.DynamicFactor);
		if (a.IncludeSelfWeight)
		{
			Dictionary<string, Vec3> dictionary2 = DesignCheck.SelfWeightLoads(t, fallback, DesignCheck.MassConnections(t, fallback, a));
			if (dictionary2.Count > 0)
			{
				Truss truss = t.Clone();
				truss.Loads.Clear();
				foreach (KeyValuePair<string, Vec3> item in dictionary2)
				{
					truss.AddLoad(item.Key, item.Value.X, item.Value.Y, item.Value.Z);
				}
				foreach (KeyValuePair<Member, double> force in TrussSolver.SolveStiffness(truss, ea).Forces)
				{
					dictionary[force.Key] = (dictionary.TryGetValue(force.Key, out var value) ? (value + force.Value) : force.Value);
				}
			}
		}
		return dictionary;
	}

	public static List<(double steel, double alu, List<Candidate> cands)> ThicknessCombos(OptimizerSettings o)
	{
		double[] array = ((o.UseSteel && o.SteelThicknesses.Length != 0) ? o.SteelThicknesses : new double[1]);
		double[] array2 = ((o.UseAluminium && o.AluThicknesses.Length != 0) ? o.AluThicknesses : new double[1]);
		List<(double, double, List<Candidate>)> list = new List<(double, double, List<Candidate>)>();
		double[] array3 = array;
		foreach (double num in array3)
		{
			double[] array4 = array2;
			foreach (double num2 in array4)
			{
				List<Candidate> list2 = Candidates(o, num, num2);
				if (list2.Count > 0)
				{
					list.Add((num, num2, list2));
				}
			}
		}
		return list;
	}

	public static OptimizerResult Run(Truss t, Materiaal fallback, AnalysisSettings a, OptimizerSettings o, CancellationToken ct = default(CancellationToken), IProgress<string>? progress = null, List<Candidate>? candidates = null, List<(double steel, double alu, List<Candidate> cands)>? combos = null)
	{
		if (candidates != null)
		{
			return RunFixed(t, fallback, a, o, ct, progress, candidates);
		}
		if (combos == null)
		{
			combos = ThicknessCombos(o);
		}
		if (combos.Count == 0)
		{
			return RunFixed(t, fallback, a, o, ct, progress, new List<Candidate>());
		}
		OptimizerResult optimizerResult = null;
		foreach (var (num, num2, candidates2) in combos)
		{
			ct.ThrowIfCancellationRequested();
			progress?.Report($"sheets steel {num:0.#} mm / aluminium {num2:0.#} mm");
			OptimizerResult optimizerResult2 = RunFixed(t, fallback, a, o, ct, null, candidates2);
			DesignResult? design = optimizerResult2.Design;
			optimizerResult2.SteelThickness = ((design != null && design.Members.Any((MemberEval m) =>
			{
				Materiaal material = m.Material;
				return material != null && !material.IsAlu;
			})) ? num : 0.0);
			DesignResult? design2 = optimizerResult2.Design;
			optimizerResult2.AluThickness = ((design2 != null && design2.Members.Any((MemberEval m) => m.Material?.IsAlu ?? false)) ? num2 : 0.0);
			if (optimizerResult == null || Better(optimizerResult2, optimizerResult))
			{
				optimizerResult = optimizerResult2;
			}
		}
		OptimizerResult optimizerResult3 = optimizerResult;
		optimizerResult3.Log.Insert(0, "Sheets: " + ((optimizerResult3.SteelThickness > 0.0) ? $"steel {optimizerResult3.SteelThickness:0.#} mm" : "no steel") + ", " + ((optimizerResult3.AluThickness > 0.0) ? $"aluminium {optimizerResult3.AluThickness:0.#} mm" : "no aluminium") + $" (best of {combos.Count} thickness combinations).");
		return optimizerResult3;
	}

	private static bool Better(OptimizerResult r, OptimizerResult than)
	{
		if (r.Valid != than.Valid)
		{
			return r.Valid;
		}
		if (r.NoSolution.Count != than.NoSolution.Count)
		{
			return r.NoSolution.Count < than.NoSolution.Count;
		}
		return (r.Design?.TotalMass ?? double.MaxValue) < (than.Design?.TotalMass ?? double.MaxValue);
	}

	private static OptimizerResult RunFixed(Truss t, Materiaal fallback, AnalysisSettings a, OptimizerSettings o, CancellationToken ct, IProgress<string>? progress, List<Candidate> candidates)
	{
		Truss work = t.Clone();
		OptimizerResult res = new OptimizerResult
		{
			Model = work
		};
		List<Candidate> cands = candidates ?? Candidates(o);
		res.Candidates = cands.Count;
		if (cands.Count == 0)
		{
			res.Log.Add("No candidate profiles: allow at least one material and one shape.");
			return res;
		}
		Dictionary<Member, string> labels = Naming.MemberLabels(work);
		Dictionary<Member, bool> forced = new Dictionary<Member, bool>();
		Iterate(o.Iterations);
		if (o.RespectSheets && o.UseSteel && o.UseAluminium)
		{
			for (int i = 0; i < work.Members.Count; i++)
			{
				NestingResult nest = Nesting.Nest(Nesting.Pieces(work, fallback, labels, o.Sheets), o.Sheets);
				List<bool> list = new bool[2] { false, true }.Where((bool flag) => nest.Sheets.Any((SheetLayout s) => s.Alu == flag && s.Extra)).ToList();
				if (list.Count == 0)
				{
					break;
				}
				bool alu0 = list[0];
				Dictionary<Member, double> dictionary = DesignForces(work, fallback, a);
				Member? member = null;
				double num = double.PositiveInfinity;
				foreach (Member member2 in work.Members)
				{
					Profiel profiel = DesignCheck.ProfileOf(work, member2);
					if (profiel == null || DesignCheck.MaterialOf(profiel, fallback).IsAlu != alu0 || forced.ContainsKey(member2))
					{
						continue;
					}
					double L = work.Length(member2);
					double n = (dictionary.TryGetValue(member2, out var value) ? value : 0.0);
					Candidate candidate = cands.FirstOrDefault((Candidate c) => c.Material.IsAlu != alu0 && Fits(c, n, L, a, o.MaxUtil));
					if ((object)candidate != null)
					{
						double num2 = (candidate.MassPerM - profiel.A * 1E-06 * DesignCheck.MaterialOf(profiel, fallback).Rho) * L / Math.Max(profiel.Strook * L, 1E-09);
						if (num2 < num)
						{
							num = num2;
							member = member2;
						}
					}
				}
				if (!member.HasValue)
				{
					res.Log.Add("The " + (alu0 ? "aluminium" : "steel") + " sheet is full and no member can move to the other material.");
					break;
				}
				forced[member.Value] = !alu0;
				res.Log.Add(labels[member.Value] + " moved to " + ((!alu0) ? "aluminium" : "steel") + " to fit the sheets.");
				Iterate(3);
			}
		}
		res.Design = DesignCheck.Run(work, fallback, a, labels);
		res.Nesting = Nesting.Nest(Nesting.Pieces(work, fallback, labels, o.Sheets), o.Sheets);
		if (res.NoSolution.Count > 0)
		{
			res.Log.Add($"{res.NoSolution.Count} member(s) have no profile that is strong enough: " + string.Join(", ", res.NoSolution.Select((Member m) => labels[m])));
		}
		return res;
		void Iterate(int max)
		{
			for (int j = 1; j <= max; j++)
			{
				ct.ThrowIfCancellationRequested();
				Dictionary<Member, double> dictionary2 = DesignForces(work, fallback, a);
				int num3 = 0;
				res.NoSolution.Clear();
				foreach (Member m in work.Members)
				{
					double l = work.Length(m);
					double n2 = (dictionary2.TryGetValue(m, out var value2) ? value2 : 0.0);
					Candidate candidate2 = null;
					foreach (Candidate item in cands)
					{
						if ((!forced.TryGetValue(m, out var value3) || item.Material.IsAlu == value3) && Fits(item, n2, l, a, o.MaxUtil))
						{
							candidate2 = item;
							break;
						}
					}
					if ((object)candidate2 == null)
					{
						res.NoSolution.Add(m);
						candidate2 = (from c in cands
							where !forced.TryGetValue(m, out var value5) || c.Material.IsAlu == value5
							orderby c.Profile.Imin descending
							select c).First();
					}
					if (!work.Profiles.TryGetValue(m, out string value4) || value4 != candidate2.Profile.Naam)
					{
						work.Profiles[m] = candidate2.Profile.Naam;
						num3++;
					}
				}
				res.Iterations++;
				progress?.Report($"Iteration {res.Iterations}: {num3} member(s) changed");
				if (num3 == 0)
				{
					break;
				}
			}
		}
	}

	public static List<OptimizerResult> SearchLayouts(Requirements e, Materiaal fallback, AnalysisSettings a, OptimizerSettings o, int thoroughness = 1, int keep = 10, CancellationToken ct = default(CancellationToken), IProgress<string>? progress = null)
	{
		OptimizerSettings quick = o.Clone();
		quick.Iterations = 4;
		quick.RespectSheets = false;
		List<(double steel, double alu, List<Candidate> cands)> combos = ThicknessCombos(quick);
		List<(string naam, Truss t)> layouts = new List<(string, Truss)>();
		foreach (Family item in Templates.ProjectFamilies(e, thoroughness))
		{
			foreach (Dictionary<string, double> item2 in Templates.Combinations(item.Space))
			{
				Truss truss;
				try
				{
					truss = item.Build(item2);
				}
				catch (InvalidOperationException)
				{
					continue;
				}
				truss.Eisen = e.Clone();
				if (e.GeometryOk(truss))
				{
					truss.Title = item.Name + ": " + string.Join(", ", item2.Select((KeyValuePair<string, double> kv) => $"{kv.Key} {kv.Value:0.###}"));
					layouts.Add((item.Name, truss));
				}
			}
		}
		ConcurrentBag<OptimizerResult> uit = new ConcurrentBag<OptimizerResult>();
		int klaar = 0;
		ParallelOptions po = new ParallelOptions
		{
			CancellationToken = ct,
			MaxDegreeOfParallelism = Environment.ProcessorCount
		};
		Parallel.ForEach(layouts, po, ((string naam, Truss t) l) =>
		{
			try
			{
				OptimizerResult optimizerResult = Run(l.t, fallback, a, quick, ct, null, null, combos);
				if (optimizerResult.Design != null && optimizerResult.NoSolution.Count == 0 && optimizerResult.Design.StrengthOk)
				{
					uit.Add(optimizerResult);
				}
			}
			catch (InvalidOperationException)
			{
			}
			int num = Interlocked.Increment(ref klaar);
			if (num % 8 == 0 || num == layouts.Count)
			{
				progress?.Report($"{num} / {layouts.Count} layouts analysed on {po.MaxDegreeOfParallelism} cores, {uit.Count} valid");
			}
		});
		return uit.OrderBy((OptimizerResult x) => x.Design.TotalMass).Take(keep).ToList();
	}
}
