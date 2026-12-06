namespace VakwerkFBD.App;

public record Veld(string Key, string Label, string Default, string[]? Keuzes = null)
{
	public static readonly string[] JaNee = new string[2] { "yes", "no" };
}
