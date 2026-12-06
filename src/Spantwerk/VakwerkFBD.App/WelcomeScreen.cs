using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Solver;

namespace VakwerkFBD.App;

public class WelcomeScreen : Grid
{
	private readonly StackPanel _recent = new StackPanel();

	public event Action<int>? NewModel;

	public event Action<string>? Template;

	public event Action<string?>? Generator;

	public event Action? OpenFile;

	public event Action<string>? OpenRecent;

	public event Action<string?>? SimulationLab;

	public event Action? Close;

	public WelcomeScreen()
	{
		Background = Stijl.Venster;
		ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(240.0)
		});
		ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(320.0)
		});
		DockPanel dockPanel = new DockPanel
		{
			Background = Stijl.Kopbalk
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(22.0, 26.0, 18.0, 10.0)
		};
		stackPanel.Children.Add(new Image
		{
			Source = AppInfo.Icoon,
			Width = 64.0,
			Height = 64.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Spantwerk",
			Foreground = Brushes.White,
			FontSize = 26.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Design, analyse and optimize trusses",
			Foreground = Stijl.KopbalkTekst,
			Opacity = 0.75,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Version 4.2.0",
			Foreground = Stijl.KopbalkTekst,
			Opacity = 0.5,
			FontSize = 11.0,
			Margin = new Thickness(0.0, 6.0, 0.0, 24.0)
		});
		stackPanel.Children.Add(Zijknop("\ue710", "New 2D truss", () =>
		{
			NewModel?.Invoke(2);
		}));
		stackPanel.Children.Add(Zijknop("\ue7f8", "New 3D truss", () =>
		{
			NewModel?.Invoke(3);
		}));
		stackPanel.Children.Add(Zijknop("\ue8e5", "Open project...", () =>
		{
			OpenFile?.Invoke();
		}));
		stackPanel.Children.Add(Zijknop("\ue9d9", "Simulation lab", () =>
		{
			SimulationLab?.Invoke(null);
		}));
		stackPanel.Children.Add(Zijknop("\ue946", "How it works", () =>
		{
			new HowItWorksDialog(Window.GetWindow(this)).ShowDialog();
		}));
		DockPanel.SetDock(stackPanel, Dock.Top);
		dockPanel.Children.Add(stackPanel);
		CheckBox vink = new CheckBox
		{
			Content = new TextBlock
			{
				Text = "Show this screen at start-up",
				Foreground = Stijl.KopbalkTekst
			},
			IsChecked = AppSettings.Current.ShowWelcome,
			Margin = new Thickness(22.0, 0.0, 12.0, 18.0),
			VerticalAlignment = VerticalAlignment.Bottom
		};
		vink.Click += (object _, RoutedEventArgs _) =>
		{
			AppSettings.Current.ShowWelcome = vink.IsChecked == true;
			AppSettings.Current.Save();
		};
		DockPanel.SetDock(vink, Dock.Bottom);
		dockPanel.Children.Add(vink);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(22.0, 0.0, 12.0, 14.0)
		};
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Language",
			Foreground = Stijl.KopbalkTekst,
			Opacity = 0.75,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		});
		stackPanel2.Children.Add(TaalKnop.Maak(donker: true));
		DockPanel.SetDock(stackPanel2, Dock.Bottom);
		dockPanel.Children.Add(stackPanel2);
		dockPanel.Children.Add(new Border());
		Children.Add(dockPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			Margin = new Thickness(36.0, 26.0, 24.0, 26.0)
		};
		DockPanel dockPanel2 = new DockPanel();
		Button element = Stijl.Tekstknop("Go to the editor  →", () =>
		{
			Close?.Invoke();
		}, accent: true, 150.0);
		DockPanel.SetDock(element, Dock.Right);
		dockPanel2.Children.Add(element);
		StackPanel element2 = new StackPanel
		{
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = "Welcome",
					FontSize = 28.0,
					FontWeight = FontWeights.SemiBold,
					Foreground = Kleuren.Tekst
				},
				(UIElement)new TextBlock
				{
					Text = "Design, calculate and optimize the lightest truss for your project.",
					Foreground = Stijl.TekstZacht,
					FontSize = 14.0
				}
			}
		};
		dockPanel2.Children.Add(element2);
		stackPanel3.Children.Add(dockPanel2);
		stackPanel3.Children.Add(Kop("Create"));
		WrapPanel element3 = new WrapPanel
		{
			Children = 
			{
				(UIElement)Tegel("\ue7ad", "Build your own truss", "Empty 2D drawing: place nodes, connect members, use symmetry and auto members.", () =>
				{
					NewModel?.Invoke(2);
				}),
				(UIElement)Tegel("\ue7f8", "3D truss", "Empty 3D model; or draw in 2D and use '2D to 3D'.", () =>
				{
					NewModel?.Invoke(3);
				}),
				(UIElement)Tegel("\ue8fd", "Truss generator", "Warren, Pratt, Howe, K-truss, Fink or arch with your own span and height.", () =>
				{
					Generator?.Invoke(null);
				}),
				(UIElement)Tegel("\ue8e5", "Open a project", "A .vwp file from Spantwerk or VakwerkFBD.", () =>
				{
					OpenFile?.Invoke();
				})
			}
		};
		stackPanel3.Children.Add(element3);
		stackPanel3.Children.Add(Kop("Build from a project template  (SEM1, with the requirements of the project booklet)"));
		WrapPanel wrapPanel = new WrapPanel();
		(string, string)[] array = new (string, string)[3]
		{
			("KUBO", "Greenhouse roof truss over a 900 × 700 mm free space, heating element of 70 kg in the middle."),
			("Octatube", "Roof with a cantilever; 70 kg hangs from a carabiner at the tip."),
			("Mammoet", "Quay crane that lifts 70 kg over the water; the base plate is the only support.")
		};
		for (int num = 0; num < array.Length; num++)
		{
			var (naam, tekst) = array[num];
			wrapPanel.Children.Add(Projectkaart(naam, tekst, "Open template", () =>
			{
				Template?.Invoke(naam);
			}));
		}
		stackPanel3.Children.Add(wrapPanel);
		stackPanel3.Children.Add(Kop("Simulations  (test profiles, search the lightest layout)"));
		WrapPanel wrapPanel2 = new WrapPanel();
		foreach (string naam2 in Requirements.ProjectNames)
		{
			wrapPanel2.Children.Add(Projectkaart(naam2 + " simulation", "Load the project truss with strip, L, U, box, 2L or 2U profiles in steel or aluminium, compare mass, failure load and efficiency, or let the lab search all layouts.", "Open in the lab", () =>
			{
				SimulationLab?.Invoke(naam2);
			}, naam2, simulatie: true));
		}
		stackPanel3.Children.Add(wrapPanel2);
		stackPanel3.Children.Add(Kop("Truss types"));
		WrapPanel wrapPanel3 = new WrapPanel();
		string[] types = Generators.Types;
		foreach (string t in types)
		{
			Button button = Stijl.Tekstknop(t, () =>
			{
				Generator?.Invoke(t);
			}, accent: false, 0.0);
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			wrapPanel3.Children.Add(button);
		}
		stackPanel3.Children.Add(wrapPanel3);
		ScrollViewer element4 = new ScrollViewer
		{
			Content = stackPanel3,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		Grid.SetColumn(element4, 1);
		Children.Add(element4);
		Border border = new Border
		{
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0, 0.0, 0.0, 0.0)
		};
		StackPanel stackPanel4 = new StackPanel
		{
			Margin = new Thickness(20.0, 28.0, 20.0, 20.0)
		};
		stackPanel4.Children.Add(new TextBlock
		{
			Text = "Recent",
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		});
		stackPanel4.Children.Add(_recent);
		stackPanel4.Children.Add(new Border
		{
			Height = 1.0,
			Background = Stijl.Rand,
			Margin = new Thickness(0.0, 16.0, 0.0, 12.0)
		});
		stackPanel4.Children.Add(new TextBlock
		{
			Text = "Tips",
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		});
		types = new string[5] { "Press M to switch the symmetry line on: everything you draw is mirrored.", "Place a few nodes and press A (Auto members) to connect them.", "Colour by Utilisation shows where the weak spots are.", "Optimize (F6) compares steel and aluminium for every member.", "Analysis > Show deflection animates how far the truss bends." };
		foreach (string text in types)
		{
			stackPanel4.Children.Add(new TextBlock
			{
				Text = "•  " + text,
				TextWrapping = TextWrapping.Wrap,
				Foreground = Stijl.TekstZacht,
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
			});
		}
		border.Child = new ScrollViewer
		{
			Content = stackPanel4,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		Grid.SetColumn(border, 2);
		Children.Add(border);
		Refresh();
	}

	public void Refresh()
	{
		_recent.Children.Clear();
		List<string> list = AppSettings.Current.RecentFiles.Where(File.Exists).Take(8).ToList();
		if (list.Count == 0)
		{
			_recent.Children.Add(new TextBlock
			{
				Text = "No recent projects yet. Saved projects appear here.",
				Foreground = Stijl.TekstZacht,
				TextWrapping = TextWrapping.Wrap
			});
			return;
		}
		foreach (string p in list)
		{
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = Path.GetFileNameWithoutExtension(p),
				FontWeight = FontWeights.SemiBold,
				TextTrimming = TextTrimming.CharacterEllipsis
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = Path.GetDirectoryName(p),
				Foreground = Stijl.TekstZacht,
				FontSize = 11.0,
				TextTrimming = TextTrimming.CharacterEllipsis
			});
			Button button = Stijl.Tekstknop("", () =>
			{
				OpenRecent?.Invoke(p);
			}, accent: false, 0.0);
			button.Content = stackPanel;
			button.HorizontalContentAlignment = HorizontalAlignment.Left;
			button.Background = Brushes.Transparent;
			button.BorderBrush = Brushes.Transparent;
			button.Margin = new Thickness(-8.0, 0.0, 0.0, 2.0);
			button.ToolTip = p;
			_recent.Children.Add(button);
		}
	}

	private static TextBlock Kop(string t)
	{
		return new TextBlock
		{
			Text = t,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Kleuren.Tekst,
			Margin = new Thickness(0.0, 24.0, 0.0, 10.0)
		};
	}

	private static Button Zijknop(string glyph, string tekst, Action a)
	{
		Button button = new Button();
		button.Content = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = glyph,
					FontFamily = Stijl.Iconen,
					Foreground = Brushes.White,
					FontSize = 15.0,
					Width = 26.0,
					VerticalAlignment = VerticalAlignment.Center
				},
				(UIElement)new TextBlock
				{
					Text = tekst,
					Foreground = Brushes.White,
					FontSize = 13.5,
					VerticalAlignment = VerticalAlignment.Center
				}
			}
		};
		button.Background = Brushes.Transparent;
		button.BorderThickness = new Thickness(0.0);
		button.Padding = new Thickness(10.0, 8.0, 10.0, 8.0);
		button.Margin = new Thickness(-10.0, 0.0, 0.0, 2.0);
		button.HorizontalContentAlignment = HorizontalAlignment.Left;
		button.Cursor = Cursors.Hand;
		button.Template = HoverTemplate(Kleuren.B("#ffffff", 0.1));
		button.Click += (object _, RoutedEventArgs _) =>
		{
			a();
		};
		return button;
	}

	private static ControlTemplate HoverTemplate(Brush hover, Brush? rand = null)
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border), "bd");
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10.0));
		frameworkElementFactory.SetBinding(Border.BackgroundProperty, new Binding("Background")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.PaddingProperty, new Binding("Padding")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetBinding(FrameworkElement.HorizontalAlignmentProperty, new Binding("HorizontalContentAlignment")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		ControlTemplate controlTemplate = new ControlTemplate(typeof(Button))
		{
			VisualTree = frameworkElementFactory
		};
		Trigger trigger = new Trigger
		{
			Property = UIElement.IsMouseOverProperty,
			Value = true
		};
		trigger.Setters.Add(new Setter(Border.BackgroundProperty, hover, "bd"));
		if (rand != null)
		{
			trigger.Setters.Add(new Setter(Border.BorderBrushProperty, rand, "bd"));
		}
		controlTemplate.Triggers.Add(trigger);
		return controlTemplate;
	}

	private static Button Kaartknop(UIElement inhoud, Action a, double breedte)
	{
		Button button = new Button();
		button.Content = inhoud;
		button.Width = breedte;
		button.Background = Stijl.Paneel;
		button.BorderBrush = Stijl.Rand;
		button.BorderThickness = new Thickness(1.0);
		button.Padding = new Thickness(16.0, 14.0, 16.0, 14.0);
		button.Margin = new Thickness(0.0, 0.0, 12.0, 12.0);
		button.Cursor = Cursors.Hand;
		button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
		button.Template = HoverTemplate(Kleuren.B("#f5f8ff"), Stijl.Accent);
		button.Click += (object _, RoutedEventArgs _) =>
		{
			a();
		};
		return button;
	}

	private static Button Tegel(string glyph, string titel, string tekst, Action a)
	{
		return Kaartknop(new StackPanel
		{
			Children = 
			{
				(UIElement)new Border
				{
					Width = 40.0,
					Height = 40.0,
					CornerRadius = new CornerRadius(10.0),
					Background = Stijl.AccentZacht,
					HorizontalAlignment = HorizontalAlignment.Left,
					Child = new TextBlock
					{
						Text = glyph,
						FontFamily = Stijl.Iconen,
						FontSize = 20.0,
						Foreground = Stijl.Accent,
						HorizontalAlignment = HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center
					}
				},
				(UIElement)new TextBlock
				{
					Text = titel,
					FontWeight = FontWeights.SemiBold,
					FontSize = 14.0,
					Margin = new Thickness(0.0, 10.0, 0.0, 2.0)
				},
				(UIElement)new TextBlock
				{
					Text = tekst,
					Foreground = Stijl.TekstZacht,
					TextWrapping = TextWrapping.Wrap,
					FontSize = 12.0
				}
			}
		}, a, 210.0);
	}

	private static Button Projectkaart(string titel, string tekst, string actie, Action a, string? project = null, bool simulatie = false)
	{
		StackPanel stackPanel = new StackPanel();
		if (project == null)
		{
			project = titel;
		}
		Border element = new Border
		{
			Height = 120.0,
			CornerRadius = new CornerRadius(8.0),
			Background = (simulatie ? new LinearGradientBrush(Kleuren.C("#0f1f3d"), Kleuren.C("#23407a"), 90.0) : Kleuren.Achtergrond),
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0),
			ClipToBounds = true,
			Child = new Image
			{
				Source = Voorbeeld(project, simulatie),
				Margin = new Thickness(8.0),
				Stretch = Stretch.Uniform
			}
		};
		stackPanel.Children.Add(element);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(new TextBlock
		{
			Text = titel,
			FontWeight = FontWeights.SemiBold,
			FontSize = 14.0
		});
		if (simulatie)
		{
			stackPanel2.Children.Add(new Border
			{
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				Child = Stijl.Badge("LAB", Stijl.Accent, Stijl.AccentZacht)
			});
		}
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = tekst,
			Foreground = Stijl.TekstZacht,
			TextWrapping = TextWrapping.Wrap,
			FontSize = 12.0,
			Margin = new Thickness(0.0, 2.0, 0.0, 8.0),
			Height = 48.0
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = actie + "  →",
			Foreground = Stijl.Accent,
			FontWeight = FontWeights.SemiBold
		});
		return Kaartknop(stackPanel, a, 260.0);
	}

	private static ImageSource? Voorbeeld(string project, bool simulatie)
	{
		try
		{
			Truss truss = Templates.Project(project);
			Requirements eisen = truss.Eisen;
			DrawingGroup drawingGroup = new DrawingGroup();
			using (DrawingContext drawingContext = drawingGroup.Open())
			{
				drawingContext.DrawRectangle(Kleuren.B("#e2bb6f"), null, new Rect(0.0, S(0.012), S(eisen.Pallet.Breedte), S(0.05)));
				foreach (FreeSpace vrijeRuimte in eisen.VrijeRuimtes)
				{
					drawingContext.DrawRectangle((vrijeRuimte.Y1 <= 1E-09) ? Kleuren.B("#7cc4ef", 0.6) : Kleuren.B("#2e86de", simulatie ? 0.25 : 0.15), null, new Rect(new Point(S(vrijeRuimte.X0), 0.0 - S(vrijeRuimte.Y0)), new Point(S(vrijeRuimte.X1), 0.0 - S(vrijeRuimte.Y1))));
				}
				foreach (CircleSpace cirkel in eisen.Cirkels)
				{
					drawingContext.DrawEllipse(Kleuren.B("#f5d0c5", 0.8), null, new Point(S(cirkel.X), 0.0 - S(cirkel.Y)), S(cirkel.D / 2.0), S(cirkel.D / 2.0));
				}
				Dictionary<Member, double> dictionary = null;
				try
				{
					dictionary = TrussSolver.SolveAuto(truss).Forces;
				}
				catch (InvalidOperationException)
				{
				}
				double num = ((dictionary == null || dictionary.Count == 0) ? 1.0 : Math.Max(((IEnumerable<double>)dictionary.Values).Max((Func<double, double>)Math.Abs), 1E-09));
				foreach (Member member in truss.Members)
				{
					Color c = ((simulatie && dictionary != null) ? Kleuren.Sample(Kleuren.UtilScale, Math.Abs(dictionary[member]) / num) : Kleuren.C("#34495e"));
					drawingContext.DrawLine(new Pen(Kleuren.B(c), simulatie ? 2.2 : 1.6)
					{
						StartLineCap = PenLineCap.Round,
						EndLineCap = PenLineCap.Round
					}, P(truss.P(member.A)), P(truss.P(member.B)));
				}
				foreach (KeyValuePair<string, Vec3> load in truss.Loads)
				{
					Point point = P(truss.P(load.Key));
					drawingContext.DrawLine(Kleuren.P(Kleuren.B("#ef6c00"), 2.0), new Point(point.X, point.Y - 16.0), point);
				}
			}
			drawingGroup.Freeze();
			DrawingImage drawingImage = new DrawingImage(drawingGroup);
			drawingImage.Freeze();
			return drawingImage;
		}
		catch (Exception)
		{
			return null;
		}
		static Point P(Vec3 p)
		{
			return new Point(S(p.X), 0.0 - S(p.Y));
		}
		static double S(double v)
		{
			return v * 100.0;
		}
	}
}
