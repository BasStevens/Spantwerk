namespace VakwerkFBD.Core.Model;

public readonly record struct Member(string A, string B)
{
	public bool Has(string n)
	{
		if (!(A == n))
		{
			return B == n;
		}
		return true;
	}

	public string Other(string n)
	{
		if (!(A == n))
		{
			return A;
		}
		return B;
	}

	public override string ToString()
	{
		return A + "-" + B;
	}
}
