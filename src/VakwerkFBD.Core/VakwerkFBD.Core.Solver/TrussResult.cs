using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Solver;

public class TrussResult
{
	public Dictionary<Member, double> Forces { get; } = new Dictionary<Member, double>();

	public List<Reaction> Reactions { get; } = new List<Reaction>();

	public Dictionary<string, Vec3>? Displacements { get; set; }

	public string Method { get; set; } = "";

	public double Residual { get; set; }

	public Determinacy Determinacy { get; set; }

	public double MillisecondsUsed { get; set; }

	public double MaxAbsForce
	{
		get
		{
			if (Forces.Count != 0)
			{
				return Forces.Values.Max((double v) => Math.Abs(v));
			}
			return 0.0;
		}
	}
}
