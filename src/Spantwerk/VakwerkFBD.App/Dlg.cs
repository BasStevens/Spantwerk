using System.Linq;
using System.Windows;

namespace VakwerkFBD.App;

public static class Dlg
{
	public static MessageBoxResult Show(Window owner, string tekst, string titel, MessageBoxButton knoppen = MessageBoxButton.OK, MessageBoxImage icoon = MessageBoxImage.None)
	{
		return MessageBox.Show(owner, Vertaal(tekst), Lang.T(titel), knoppen, icoon);
	}

	private static string Vertaal(string s)
	{
		if (!Lang.Dutch)
		{
			return s;
		}
		string text = Lang.T(s);
		if (text != s)
		{
			return text;
		}
		return string.Join("\n", from r in s.Split('\n')
			select Lang.T(r));
	}
}
