using System;

namespace VakwerkFBD.Core.Sterkte;

public class KeyError : Exception
{
	public KeyError(string m)
		: base(m)
	{
	}
}
