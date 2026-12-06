using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public class NestingWindow : Window
{
	public NestingWindow(Window owner, NestingResult n, SheetSettings s, string titel)
	{
		NestingWindow owner2 = this;
		Owner = owner;
		Title = "Cutting plan - " + titel;
		Width = 1180.0;
		Height = 780.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Background = Stijl.Venster;
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 12.5;
		Grid grid = new Grid
		{
			Margin = new Thickness(10.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.3, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		StackPanel stackPanel = new StackPanel();
		TextBlock element = new TextBlock
		{
			Text = (n.Fits ? "✔  All strips fit on the available sheets" : "✖  The strips do NOT fit on the available sheets"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = (n.Fits ? Stijl.Goed : Stijl.Fout),
			Margin = new Thickness(4.0, 0.0, 0.0, 4.0)
		};
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(Stijl.Zacht($"Steel: {n.Area(alu: false) / 10000.0:0} cm² in {n.SheetsNeeded(alu: false)} sheet(s) of {s.SteelLength:0} × {s.SteelWidth:0} (available {s.SteelSheets}).   Aluminium: {n.Area(alu: true) / 10000.0:0} cm² in {n.SheetsNeeded(alu: true)} sheet(s) of {s.AluLength:0} × {s.AluWidth:0} (available {s.AluSheets}).   Cutting loss {s.Kerf:0.#} mm between strips; strips longer than {s.MaxStrip:0} mm are made of two parts."));
		if (n.TooLarge.Count > 0)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = "Too large for a sheet: " + string.Join(", ", n.TooLarge.Select((CutPiece p) => p.Id)),
				Foreground = Stijl.Fout,
				TextWrapping = TextWrapping.Wrap
			});
		}
		foreach (SheetLayout item in from x in n.Sheets
			orderby x.Alu, x.Index
			select x)
		{
			stackPanel.Children.Add(Plaat(item));
		}
		if (n.Sheets.Count == 0)
		{
			stackPanel.Children.Add(Stijl.Zacht("No sheet profiles."));
		}
		ScrollViewer element2 = new ScrollViewer
		{
			Content = stackPanel,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		grid.Children.Add(element2);
		DockPanel dockPanel = new DockPanel();
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		stackPanel2.Children.Add(Stijl.Knop("\ue74e", "Save cutting list (CSV)", "Strips to cut and fold, for Excel", () =>
		{
			SaveFileDialog saveFileDialog = new SaveFileDialog
			{
				Filter = "CSV for Excel (*.csv)|*.csv",
				FileName = "cutting list.csv"
			};
			if (saveFileDialog.ShowDialog(owner2) == true)
			{
				File.WriteAllText(saveFileDialog.FileName, CuttingListCsv(n.Pieces, (n.Pieces.Count <= 0) ? 2.0 : (Profielen.Zoek(n.Pieces[0].Profile)?.T ?? 2.0)), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			}
		}, groot: false));
		DockPanel.SetDock(stackPanel2, Dock.Top);
		dockPanel.Children.Add(stackPanel2);
		GridView gridView = new GridView();
		(string, string, double)[] array = new (string, string, double)[7]
		{
			("Piece", "Stuk", 64.0),
			("Member", "Staaf", 56.0),
			("Profile", "Profiel", 120.0),
			("Metal", "Metaal", 72.0),
			("Strip width", "Strook", 74.0),
			("Length", "Lengte", 64.0),
			("Folding", "Zetten", 220.0)
		};
		for (int num = 0; num < array.Length; num++)
		{
			var (header, path, width) = array[num];
			gridView.Columns.Add(new GridViewColumn
			{
				Header = header,
				DisplayMemberBinding = new Binding(path),
				Width = width
			});
		}
		ListView element3 = new ListView
		{
			View = gridView,
			ItemsSource = n.Pieces.OrderBy((CutPiece p) => p.Alu).ThenBy((CutPiece p) => p.Id, StringComparer.Ordinal).Select(Rij)
				.ToList()
		};
		dockPanel.Children.Add(element3);
		Grid.SetColumn(dockPanel, 1);
		grid.Children.Add(dockPanel);
		Content = grid;
	}

	private static string F(double v)
	{
		return v.ToString("0.#", CultureInfo.InvariantCulture);
	}

	public static string Folding(CutPiece c)
	{
		Profiel profiel = Profielen.Zoek(c.Profile);
		if (profiel == null)
		{
			return "";
		}
		double t = profiel.T;
		string text;
		switch (profiel.Vorm)
		{
		case "strip":
			text = "no bends (flat)";
			break;
		case "hoek":
		case "2L":
			text = "1 × 90° in the middle: legs " + F(profiel.H) + " + " + F(profiel.H);
			break;
		case "U":
			text = "2 × 90°: flanges " + F(profiel.B) + ", web " + F(profiel.H);
			break;
		case "2U":
			text = "2 × 90°: flanges " + F((profiel.B - 2.0) / 2.0) + ", web " + F(profiel.H);
			break;
		case "koker":
			text = $"3 × 90° + closing seam: {F(profiel.H)} × {F(profiel.B)} outside";
			break;
		default:
			text = "";
			break;
		}
		return text + (c.Spliced ? "  (part of a spliced member)" : "") + ((t > 0.0) ? "" : "");
	}

	private static SnijRij Rij(CutPiece c)
	{
		return new SnijRij(c.Id, c.Member, Tr.Profile(c.Profile), c.Alu ? "Aluminium" : "Steel", F(c.Width) + " mm", F(c.Length) + " mm", Folding(c));
	}

	public static string CuttingListCsv(IEnumerable<CutPiece> pieces, double t)
	{
		StringBuilder stringBuilder = new StringBuilder("sep=;\r\nPiece;Member;Profile;Metal;Strip width [mm];Length [mm];Thickness [mm];Folding\r\n");
		foreach (CutPiece item in pieces.OrderBy((CutPiece p) => p.Alu).ThenBy((CutPiece p) => p.Id, StringComparer.Ordinal))
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(9, 8, stringBuilder2);
			handler.AppendFormatted(item.Id);
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Member);
			handler.AppendLiteral(";");
			handler.AppendFormatted(Tr.Profile(item.Profile));
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Alu ? "Aluminium" : "Steel");
			handler.AppendLiteral(";");
			handler.AppendFormatted(F(item.Width));
			handler.AppendLiteral(";");
			handler.AppendFormatted(F(item.Length));
			handler.AppendLiteral(";");
			handler.AppendFormatted(F(t));
			handler.AppendLiteral(";");
			handler.AppendFormatted(Folding(item));
			handler.AppendLiteral("\r\n");
			stringBuilder2.Append(ref handler);
		}
		return stringBuilder.ToString();
	}

	private static UIElement Plaat(SheetLayout s)
	{
		double num = 0.6;
		Canvas canvas = new Canvas
		{
			Width = s.Length * num,
			Height = s.Width * num,
			Background = (s.Alu ? Kleuren.B("#eef1f4") : Kleuren.B("#e8eef7")),
			ClipToBounds = true
		};
		Color c = (s.Alu ? Kleuren.C("#aab6c3") : Kleuren.C("#2f6db5"));
		foreach (PlacedPiece piece in s.Pieces)
		{
			Border element = new Border
			{
				Width = Math.Max(1.0, piece.Piece.Length * num),
				Height = Math.Max(1.0, piece.Piece.Width * num),
				Background = Kleuren.B(c, s.Alu ? 0.85 : 0.75),
				BorderBrush = Kleuren.B(Kleuren.Darker(c, 0.5)),
				BorderThickness = new Thickness(0.8),
				ToolTip = $"{piece.Piece.Id}: {Tr.Profile(piece.Piece.Profile)}, strip {F(piece.Piece.Width)} × {F(piece.Piece.Length)} mm\n{Folding(piece.Piece)}",
				Child = new TextBlock
				{
					Text = $"{piece.Piece.Id}  {F(piece.Piece.Width)}×{F(piece.Piece.Length)}",
					FontSize = 10.0,
					Foreground = (s.Alu ? Kleuren.Tekst : Brushes.White),
					Margin = new Thickness(3.0, 0.0, 0.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center,
					TextTrimming = TextTrimming.CharacterEllipsis
				}
			};
			Canvas.SetLeft(element, piece.X * num);
			Canvas.SetTop(element, piece.Y * num);
			canvas.Children.Add(element);
		}
		return new StackPanel
		{
			Margin = new Thickness(4.0, 10.0, 4.0, 6.0),
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = $"{(s.Alu ? "Aluminium" : "Steel")} sheet {s.Index}  ·  {s.Length:0} × {s.Width:0} mm  ·  used {s.Utilisation * 100.0:0} %" + (s.Extra ? "  ·  EXTRA SHEET (not available!)" : ""),
					FontWeight = FontWeights.SemiBold,
					Foreground = (s.Extra ? Stijl.Fout : Kleuren.Tekst),
					Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
				},
				(UIElement)new Border
				{
					Child = canvas,
					BorderBrush = (s.Extra ? Stijl.Fout : Stijl.Rand),
					BorderThickness = new Thickness((!s.Extra) ? 1 : 2),
					HorizontalAlignment = HorizontalAlignment.Left
				}
			}
		};
	}
}
