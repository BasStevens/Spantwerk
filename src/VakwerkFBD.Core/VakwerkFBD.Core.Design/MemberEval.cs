using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public record MemberEval(Member Member, string Label, double N, double L, Profiel? Profile, Materiaal? Material, ToetsResultaat? Check, ConnectionCheck? Connection, double UtilMember, double UtilConnection, double Util, string Governing, double Mass, double LoadFactor)
{
	public bool HasProfile => Profile != null;

	public bool SlenderOk => Check?.LamOk ?? true;

	public bool Ok
	{
		get
		{
			if (HasProfile && Util <= 1.000000001 && SlenderOk)
			{
				return Check?.Toegestaan ?? true;
			}
			return false;
		}
	}
}
