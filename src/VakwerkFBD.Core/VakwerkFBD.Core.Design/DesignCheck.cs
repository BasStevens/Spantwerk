using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Solver;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public static class DesignCheck
{
	public static Profiel? ProfileOf(Truss t, Member m)
	{
		if (!t.Profiles.TryGetValue(m, out string value))
		{
			return null;
		}
		return Profielen.Zoek(value);
	}

	public static Materiaal MaterialOf(Profiel? p, Materiaal fallback)
	{
		if (p != null)
		{
			return MateriaalAdvies.MateriaalVan(p, fallback);
		}
		return fallback;
	}

	public static Func<Member, double> EA(Truss t, Materiaal fallback)
	{
		return (Member m) =>
		{
			Profiel profiel = ProfileOf(t, m);
			return (profiel != null) ? (MaterialOf(profiel, fallback).E * profiel.A / 1000.0) : 210000.0;
		};
	}

	public static Vec3 Down(Truss t, double kN)
	{
		if (t.Dim != 2)
		{
			return new Vec3(0.0, 0.0, 0.0 - kN);
		}
		return new Vec3(0.0, 0.0 - kN, 0.0);
	}

	public static Dictionary<string, Vec3> SelfWeightLoads(Truss t, Materiaal fallback, double connectionMass = 0.0)
	{
		Dictionary<string, Vec3> loads = new Dictionary<string, Vec3>();
		foreach (Member member in t.Members)
		{
			Profiel profiel = ProfileOf(t, member);
			if (profiel != null)
			{
				double num = profiel.A * 1E-06 * MaterialOf(profiel, fallback).Rho * t.Length(member);
				Add(member.A, num * 9.81 / 2000.0);
				Add(member.B, num * 9.81 / 2000.0);
			}
		}
		if (connectionMass > 0.0 && t.NodeCount > 0)
		{
			foreach (string nodeName in t.NodeNames)
			{
				Add(nodeName, connectionMass / (double)t.NodeCount * 9.81 / 1000.0);
			}
		}
		return loads;
		void Add(string n, double kN)
		{
			loads[n] = (loads.TryGetValue(n, out var value) ? value : Vec3.Zero) + Down(t, kN);
		}
	}

	private static Truss WithLoads(Truss t, IReadOnlyDictionary<string, Vec3> loads)
	{
		Truss truss = t.Clone();
		truss.Loads.Clear();
		foreach (KeyValuePair<string, Vec3> load in loads)
		{
			truss.AddLoad(load.Key, load.Value.X, load.Value.Y, load.Value.Z);
		}
		return truss;
	}

	public static TrussResult Solve(Truss t, Func<Member, double> ea)
	{
		try
		{
			return TrussSolver.SolveStiffness(t, ea);
		}
		catch (InvalidOperationException)
		{
			TrussSolver.SolveEquilibrium(t);
			throw;
		}
	}

	private static TrussResult Combine(Truss t, TrussResult a, double fa, TrussResult? b)
	{
		TrussResult trussResult = new TrussResult
		{
			Method = a.Method,
			Determinacy = a.Determinacy,
			Residual = a.Residual,
			MillisecondsUsed = a.MillisecondsUsed + (b?.MillisecondsUsed ?? 0.0)
		};
		foreach (KeyValuePair<Member, double> force in a.Forces)
		{
			trussResult.Forces[force.Key] = fa * force.Value + ((b != null && b.Forces.TryGetValue(force.Key, out var value)) ? value : 0.0);
		}
		Dictionary<string, double> dictionary = b?.Reactions.ToDictionary((Reaction x) => x.Label, (Reaction x) => x.Value);
		foreach (Reaction reaction in a.Reactions)
		{
			trussResult.Reactions.Add(reaction with
			{
				Value = fa * reaction.Value + ((dictionary != null && dictionary.TryGetValue(reaction.Label, out var value2)) ? value2 : 0.0)
			});
		}
		if (a.Displacements != null)
		{
			trussResult.Displacements = new Dictionary<string, Vec3>();
			foreach (KeyValuePair<string, Vec3> displacement in a.Displacements)
			{
				trussResult.Displacements[displacement.Key] = displacement.Value * fa + ((b?.Displacements != null && b.Displacements.TryGetValue(displacement.Key, out var value3)) ? value3 : Vec3.Zero);
			}
		}
		return trussResult;
	}

	public static DesignResult Run(Truss t, Materiaal fallback, AnalysisSettings s, IReadOnlyDictionary<Member, string>? labels = null)
	{
		Func<Member, double> ea = EA(t, fallback);
		TrussResult trussResult = Solve(t, ea);
		double connectionMass = MassConnections(t, fallback, s);
		TrussResult trussResult2 = null;
		if (s.IncludeSelfWeight)
		{
			Dictionary<string, Vec3> dictionary = SelfWeightLoads(t, fallback, connectionMass);
			if (dictionary.Count > 0)
			{
				trussResult2 = Solve(WithLoads(t, dictionary), ea);
			}
		}
		DesignResult designResult = new DesignResult
		{
			Result = Combine(t, trussResult, s.DynamicFactor, trussResult2),
			Settings = s
		};
		designResult.ConnectionMass = connectionMass;
		if (labels == null)
		{
			labels = Naming.MemberLabels(t);
		}
		double num = Math.Max(s.SafetyFactor, 1E-09);
		double num2 = Math.Max(s.DynamicFactor, 1E-09);
		foreach (Member member in t.Members)
		{
			double num3 = t.Length(member);
			double num4 = (trussResult.Forces.TryGetValue(member, out var value) ? value : 0.0);
			double num5 = ((trussResult2 != null && trussResult2.Forces.TryGetValue(member, out var value2)) ? value2 : 0.0);
			double num6 = num2 * num4 + num5;
			string label = (labels.TryGetValue(member, out string value3) ? value3 : member.ToString());
			Profiel profiel = ProfileOf(t, member);
			if (profiel == null)
			{
				designResult.Members.Add(new MemberEval(member, label, num6, num3, null, null, null, null, 0.0, 0.0, 0.0, "no profile", 0.0, double.PositiveInfinity));
				continue;
			}
			Materiaal materiaal = MaterialOf(profiel, fallback);
			Gat gat = StaafToets.GatStandaard(materiaal);
			ToetsResultaat toetsResultaat = StaafToets.Toets(profiel, materiaal, num6 * num, num3, s.Beta, gat, s.Connections.BoltsPerEnd, s.Connections.BoltDiameter);
			ConnectionCheck connectionCheck = ((s.CheckConnections && profiel.Project) ? Connections.EndCapacity(profiel, materiaal, s.Connections) : null);
			double num7 = (((object)connectionCheck == null) ? 0.0 : (Math.Abs(num6) * num / Math.Max(connectionCheck.Capacity, 1E-09)));
			double util = toetsResultaat.Util;
			double util2 = Math.Max(util, num7);
			string governing = ((num7 > util) ? connectionCheck.Mode : toetsResultaat.Maatgevend);
			double loadFactor = double.PositiveInfinity;
			if (Math.Abs(num4) > 1E-12)
			{
				double num8 = StaafToets.Toets(profiel, materiaal, Math.Sign(num4), num3, s.Beta, gat, s.Connections.BoltsPerEnd, s.Connections.BoltDiameter).Cap;
				if ((object)connectionCheck != null)
				{
					num8 = Math.Min(num8, connectionCheck.Capacity);
				}
				loadFactor = Math.Max(0.0, (num8 - (double)Math.Sign(num4) * num5) / (Math.Abs(num4) * num2));
			}
			double num9 = profiel.A * 1E-06 * materiaal.Rho * num3;
			designResult.MemberMass += num9;
			designResult.Members.Add(new MemberEval(member, label, num6, num3, profiel, materiaal, toetsResultaat, connectionCheck, util, num7, util2, governing, num9, loadFactor));
		}
		foreach (MemberEval item in designResult.Members.Where((MemberEval e) => e.HasProfile))
		{
			if ((object)designResult.Critical == null || item.Util > designResult.Critical.Util)
			{
				designResult.Critical = item;
			}
			if (item.LoadFactor < designResult.LoadFactor)
			{
				designResult.LoadFactor = item.LoadFactor;
				designResult.FirstToFail = item;
			}
		}
		designResult.MaxUtil = designResult.Critical?.Util ?? 0.0;
		designResult.AppliedLoadKg = t.Loads.Values.Sum((Vec3 v) => v.Length) * 1000.0 / 9.81;
		Dictionary<string, Vec3> displacements = designResult.Result.Displacements;
		if (displacements != null && displacements.Count > 0)
		{
			KeyValuePair<string, Vec3> keyValuePair = displacements.OrderByDescending((KeyValuePair<string, Vec3> kv) => kv.Value.Length).First();
			designResult.MaxDeflectionMm = keyValuePair.Value.Length * 1000.0;
			designResult.MaxDeflectionNode = keyValuePair.Key;
			if (t.Loads.Count > 0)
			{
				string key = (designResult.LoadPointNode = t.Loads.OrderByDescending((KeyValuePair<string, Vec3> kv) => kv.Value.Length).First().Key);
				designResult.LoadPointDeflectionMm = (displacements.TryGetValue(key, out var value4) ? (value4.Length * 1000.0) : 0.0);
			}
		}
		return designResult;
	}

	public static double MassConnections(Truss t, Materiaal fallback, AnalysisSettings s)
	{
		if (!s.Connections.IncludeMass || t.Members.Count == 0)
		{
			return 0.0;
		}
		double key = (from m in t.Members
			select MaterialOf(ProfileOf(t, m), fallback) into x
			group x by x.Rho into g
			orderby g.Count() descending
			select g).First().Key;
		return Connections.Mass(t, s.Connections, key);
	}
}
