using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public static class Doorsnedebeeld
{
	public static ImageSource? Maak(string vorm, double h, double b, double t, bool alu)
	{
		if (h <= 2.0 * t || t <= 0.0 || h > 1000.0 || b > 1000.0)
		{
			return null;
		}
		Profiel profiel;
		try
		{
			string vorm2 = vorm;
			bool flag;
			switch (vorm)
			{
			case "hoek":
			case "2L":
			case "strip":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			profiel = Profielen.MaakPlaat(vorm2, h, flag ? h : Math.Max(b, t * 2.5), t, alu ? Optimizer.Aluminium : Optimizer.Steel);
		}
		catch (Exception)
		{
			return null;
		}
		Color c = Kleuren.MetalColor(alu ? Optimizer.Aluminium : Optimizer.Steel);
		DrawingGroup drawingGroup = new DrawingGroup();
		DrawingContext dc = drawingGroup.Open();
		try
		{
			SolidColorBrush brush = Kleuren.B(c);
			Pen pen = Kleuren.P(Kleuren.B(Kleuren.Darker(c, 0.5)), 0.4);
			double num = ((profiel.Vorm == "strip") ? profiel.H : profiel.B);
			double num2 = ((profiel.Vorm == "strip") ? profiel.T : profiel.H);
			foreach (var item5 in View3D.Platen(profiel))
			{
				double item = item5.u0;
				double item2 = item5.u1;
				double item3 = item5.w0;
				double item4 = item5.w1;
				Rect rectangle = ((profiel.Vorm == "strip") ? new Rect(item, (0.0 - t) / 2.0, item2 - item, t) : new Rect(item3, 0.0 - item2, item4 - item3, item2 - item));
				dc.DrawRectangle(brush, pen, rectangle);
			}
			Typeface ft = new Typeface("Segoe UI");
			double fs = Math.Max(num, num2) * 0.11;
			double num3 = ((profiel.Vorm == "strip") ? (profiel.H / 2.0) : (num / 2.0));
			double num4 = ((profiel.Vorm == "strip") ? ((0.0 - t) / 2.0) : ((0.0 - num2) / 2.0));
			string vorm2 = $"{h:0.#}";
			bool flag;
			switch (vorm)
			{
			case "U":
			case "koker":
			case "2U":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			T(vorm2 + (flag ? $" × {b:0.#}" : "") + $" × {t:0.#} mm", new Point(num3 + fs * 0.6, num4 - fs * 0.2));
			T($"A = {profiel.A:0} mm²   I min = {profiel.Imin:0} mm⁴", new Point(num3 + fs * 0.6, num4 + fs * 1.2));
			T($"{profiel.A * 1E-06 * (double)(alu ? 2705 : 7850) * 1000.0:0.0} g/m   strip {profiel.Strook:0} mm{((profiel.Pieces > 1) ? " × 2" : "")}", new Point(num3 + fs * 0.6, num4 + fs * 2.6));
			void T(string s, Point at)
			{
				FormattedText formattedText = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, ft, fs, Kleuren.TekstZacht, 1.0);
				dc.DrawText(formattedText, at);
			}
		}
		finally
		{
			if (dc != null)
			{
				((IDisposable)dc).Dispose();
			}
		}
		drawingGroup.Freeze();
		DrawingImage drawingImage = new DrawingImage(drawingGroup);
		drawingImage.Freeze();
		return drawingImage;
	}
}
