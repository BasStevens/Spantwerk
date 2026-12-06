using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Design;

public record GeneratedDesign(int Index, string Pattern, string Shape, string Description, OptimizerResult Result)
{
	public Truss Model => Result.Model;

	public DesignResult? Design => Result.Design;

	public bool Valid
	{
		get
		{
			if (Result.Valid)
			{
				return Result.Design.DeflectionOk;
			}
			return false;
		}
	}

	public double Mass => Result.Design?.TotalMass ?? double.MaxValue;
}
