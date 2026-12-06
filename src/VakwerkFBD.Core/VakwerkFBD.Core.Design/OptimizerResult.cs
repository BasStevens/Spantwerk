using System.Collections.Generic;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Design;

public class OptimizerResult
{
	public Truss Model { get; init; }

	public DesignResult? Design { get; set; }

	public NestingResult? Nesting { get; set; }

	public List<string> Log { get; } = new List<string>();

	public List<Member> NoSolution { get; } = new List<Member>();

	public double SteelThickness { get; set; }

	public double AluThickness { get; set; }

	public bool Valid
	{
		get
		{
			if (Design != null && NoSolution.Count == 0)
			{
				return Design.StrengthOk;
			}
			return false;
		}
	}

	public int Iterations { get; set; }

	public int Candidates { get; set; }
}
