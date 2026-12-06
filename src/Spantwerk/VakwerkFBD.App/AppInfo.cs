using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VakwerkFBD.App;

public static class AppInfo
{
	public const string Naam = "Spantwerk";

	public const string Versie = "4.2.0";

	public const string Ondertitel = "Design, analyse and optimize trusses";

	public static ImageSource? Icoon
	{
		get
		{
			try
			{
				return new BitmapImage(new Uri("pack://application:,,,/Spantwerk;component/Assets/logo.png", UriKind.Absolute));
			}
			catch (Exception)
			{
				return null;
			}
		}
	}
}
