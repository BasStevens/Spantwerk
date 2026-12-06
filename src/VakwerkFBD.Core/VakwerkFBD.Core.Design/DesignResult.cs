using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Solver;

namespace VakwerkFBD.Core.Design;

public class DesignResult
{
	public TrussResult Result { get; init; }

	public List<MemberEval> Members { get; } = new List<MemberEval>();

	public double MemberMass { get; set; }

	public double ConnectionMass { get; set; }

	public double TotalMass => MemberMass + ConnectionMass;

	public double MaxUtil { get; set; }

	public MemberEval? Critical { get; set; }

	public double LoadFactor { get; set; } = double.PositiveInfinity;

	public MemberEval? FirstToFail { get; set; }

	public double AppliedLoadKg { get; set; }

	public double FailureLoadKg
	{
		get
		{
			if (!double.IsInfinity(LoadFactor))
			{
				return AppliedLoadKg * LoadFactor;
			}
			return double.PositiveInfinity;
		}
	}

	public double WorkingLoadKg => FailureLoadKg / Math.Max(Settings.SafetyFactor, 1E-09);

	public double Efficiency
	{
		get
		{
			if (!(TotalMass > 0.0) || double.IsInfinity(FailureLoadKg))
			{
				return 0.0;
			}
			return FailureLoadKg / TotalMass;
		}
	}

	public double MaxDeflectionMm { get; set; }

	public string? MaxDeflectionNode { get; set; }

	public double LoadPointDeflectionMm { get; set; }

	public string? LoadPointNode { get; set; }

	public AnalysisSettings Settings { get; init; } = new AnalysisSettings();

	public bool AllProfiles => Members.All((MemberEval m) => m.HasProfile);

	public bool StrengthOk
	{
		get
		{
			if (AllProfiles)
			{
				return Members.All((MemberEval m) => m.Ok);
			}
			return false;
		}
	}

	public bool DeflectionOk => LoadPointDeflectionMm <= Settings.MaxDeflectionMm;

	public bool Ok
	{
		get
		{
			if (StrengthOk)
			{
				return DeflectionOk;
			}
			return false;
		}
	}
}
