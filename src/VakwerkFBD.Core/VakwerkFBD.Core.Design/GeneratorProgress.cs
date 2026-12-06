using System;

namespace VakwerkFBD.Core.Design;

public record GeneratorProgress(int Done, int Total, int Valid, GeneratedDesign Latest, GeneratedDesign? Best, bool NewBest, TimeSpan Elapsed)
{
	public TimeSpan Remaining
	{
		get
		{
			if (Done != 0)
			{
				return TimeSpan.FromSeconds(Elapsed.TotalSeconds / (double)Done * (double)(Total - Done));
			}
			return TimeSpan.Zero;
		}
	}
}
