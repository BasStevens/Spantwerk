using System;
using System.Windows;
using System.Windows.Media;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public static class Kleuren
{
	public record Stop(double At, Color Color);

	public static readonly Brush Achtergrond = B("#f7f9fc");

	public static readonly Brush Trek = B("#c62828");

	public static readonly Brush Druk = B("#1565c0");

	public static readonly Brush Nul = B("#8a96a3");

	public static readonly Brush Staaf = B("#34495e");

	public static readonly Brush Knoop = B("#22313f");

	public static readonly Brush Wit = B("#ffffff");

	public static readonly Brush WitDoor = B("#ffffff", 0.85);

	public static readonly Brush Last = B("#ef6c00");

	public static readonly Brush Reactie = B("#2e7d32");

	public static readonly Brush Oplegging = B("#6b7785");

	public static readonly Brush Selectie = B("#ff8f00");

	public static readonly Brush Raster = B("#1f3b5c", 0.06);

	public static readonly Brush RasterHoofd = B("#1f3b5c", 0.13);

	public static readonly Brush As = B("#1f3b5c", 0.35);

	public static readonly Brush Tekst = B("#1f2d3d");

	public static readonly Brush TekstZacht = B("#6b7785");

	public static readonly Brush Vrij = B("#cfe3f7", 0.55);

	public static readonly Brush VrijRand = B("#2e86de");

	public static readonly Brush VrijTekst = B("#1b4f8a");

	public static readonly Brush Water = B("#7cc4ef", 0.6);

	public static readonly Brush Pallet = B("#e2bb6f");

	public static readonly Brush PalletRand = B("#9a7b3c");

	public static readonly Brush Plaat = B("#9aa5b1");

	public static readonly Brush Cirkel = B("#f5d0c5", 0.85);

	public static readonly Brush Eis = B("#c0392b");

	public static readonly Brush Symmetrie = B("#7b1fa2");

	public static readonly Brush Gids = B("#00897b");

	public static readonly Pen RasterPen = P(Raster, 1.0);

	public static readonly Pen RasterHoofdPen = P(RasterHoofd, 1.0);

	public static readonly Pen AsPen = P(As, 1.0);

	public static readonly Pen KnoopPen = P(Knoop, 1.4);

	public static readonly Pen SelectiePen = P(Selectie, 2.2);

	public static readonly Pen RubberPen = P(Last, 1.4, 4.0, 3.0);

	public static readonly Pen OplegPen = P(Oplegging, 1.3);

	public static readonly Pen VrijPen = P(VrijRand, 1.0);

	public static readonly Pen EisPen = P(Eis, 1.0, 6.0, 4.0);

	public static readonly Pen PalletPen = P(PalletRand, 0.8);

	public static readonly Pen CirkelPen = P(Eis, 1.2);

	public static readonly Pen SymmetriePen = P(Symmetrie, 1.4, 10.0, 4.0, 2.0, 4.0);

	public static readonly Pen GidsPen = P(Gids, 1.0, 3.0, 3.0);

	public static readonly Pen OrigineelPen = P(B("#8a96a3", 0.8), 1.2, 4.0, 3.0);

	public const string SteelHex = "#2f6db5";

	public const string AluHex = "#aab6c3";

	public static readonly Brush SteelBrush = B("#2f6db5");

	public static readonly Brush AluBrush = B("#aab6c3");

	public static readonly Brush AluRand = B("#5d6b7a");

	public static readonly Stop[] UtilScale = new Stop[6]
	{
		new Stop(0.0, C("#1a9850")),
		new Stop(0.5, C("#91cf60")),
		new Stop(0.7, C("#fee08b")),
		new Stop(0.85, C("#fdae61")),
		new Stop(1.0, C("#d73027")),
		new Stop(1.25, C("#67001f"))
	};

	public static readonly Stop[] ForceScale = new Stop[5]
	{
		new Stop(-1.0, C("#08306b")),
		new Stop(-0.5, C("#4292c6")),
		new Stop(0.0, C("#cfd5dc")),
		new Stop(0.5, C("#ef6548")),
		new Stop(1.0, C("#7f0000"))
	};

	public static SolidColorBrush B(string hex, double alpha = 1.0)
	{
		Color color = (Color)ColorConverter.ConvertFromString(hex);
		color.A = (byte)Math.Round(255.0 * alpha);
		SolidColorBrush solidColorBrush = new SolidColorBrush(color);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public static SolidColorBrush B(Color c, double alpha = 1.0)
	{
		c.A = (byte)Math.Round(255.0 * alpha);
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public static Color C(string hex)
	{
		return (Color)ColorConverter.ConvertFromString(hex);
	}

	public static Pen P(Brush b, double dikte, params double[] streep)
	{
		Pen pen = new Pen(b, dikte)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};
		if (streep.Length != 0)
		{
			pen.DashStyle = new DashStyle(streep, 0.0);
		}
		pen.Freeze();
		return pen;
	}

	public static Color MetalColor(Materiaal? m)
	{
		if (m == null)
		{
			return C("#34495e");
		}
		if (m.IsAlu)
		{
			if (!m.Project)
			{
				return C("#c3ccd6");
			}
			return C("#aab6c3");
		}
		if (!m.Naam.StartsWith("S355"))
		{
			return C("#2f6db5");
		}
		return C("#1f4e8c");
	}

	public static Color Sample(Stop[] scale, double v)
	{
		if (double.IsNaN(v))
		{
			return C("#34495e");
		}
		if (v <= scale[0].At)
		{
			return scale[0].Color;
		}
		for (int i = 1; i < scale.Length; i++)
		{
			if (v <= scale[i].At)
			{
				Stop stop = scale[i - 1];
				Stop stop2 = scale[i];
				double num = (v - stop.At) / Math.Max(stop2.At - stop.At, 1E-12);
				return Color.FromRgb((byte)((double)(int)stop.Color.R + (double)(stop2.Color.R - stop.Color.R) * num), (byte)((double)(int)stop.Color.G + (double)(stop2.Color.G - stop.Color.G) * num), (byte)((double)(int)stop.Color.B + (double)(stop2.Color.B - stop.Color.B) * num));
			}
		}
		return scale[^1].Color;
	}

	public static LinearGradientBrush Gradient(Stop[] scale, bool horizontal = true)
	{
		double at = scale[0].At;
		double at2 = scale[^1].At;
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, horizontal ? 0.5 : 1.0),
			EndPoint = new Point(horizontal ? 1 : 0, horizontal ? 0.5 : 0.0)
		};
		foreach (Stop stop in scale)
		{
			linearGradientBrush.GradientStops.Add(new GradientStop(stop.Color, (stop.At - at) / (at2 - at)));
		}
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	public static Color Darker(Color c, double f = 0.65)
	{
		return Color.FromRgb((byte)((double)(int)c.R * f), (byte)((double)(int)c.G * f), (byte)((double)(int)c.B * f));
	}
}
