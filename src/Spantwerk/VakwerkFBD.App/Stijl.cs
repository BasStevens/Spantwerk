using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace VakwerkFBD.App;

public static class Stijl
{
	public static readonly Brush Venster = Kleuren.B("#eef2f7");

	public static readonly Brush Paneel = Kleuren.B("#ffffff");

	public static readonly Brush PaneelZacht = Kleuren.B("#f6f8fb");

	public static readonly Brush Rand = Kleuren.B("#dde3ea");

	public static readonly Brush Kopbalk = Kleuren.B("#0f1f3d");

	public static readonly Brush KopbalkTekst = Kleuren.B("#e8eef8");

	public static readonly Brush Accent = Kleuren.B("#2563eb");

	public static readonly Brush AccentDonker = Kleuren.B("#1d4fc4");

	public static readonly Brush AccentZacht = Kleuren.B("#dbe7ff");

	public static readonly Brush Hover = Kleuren.B("#e8eef7");

	public static readonly Brush Druk = Kleuren.B("#c9d6ea");

	public static readonly Brush TekstZacht = Kleuren.B("#5f6b7a");

	public static readonly Brush Goed = Kleuren.B("#1e8449");

	public static readonly Brush GoedZacht = Kleuren.B("#e3f4ea");

	public static readonly Brush Fout = Kleuren.B("#c0392b");

	public static readonly Brush FoutZacht = Kleuren.B("#fbe5e2");

	public static readonly Brush Let = Kleuren.B("#b9770e");

	public static readonly Brush LetZacht = Kleuren.B("#fdf2dc");

	public static readonly FontFamily Iconen = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

	public const string INieuw = "\ue710";

	public const string IOpenen = "\ue8e5";

	public const string IOpslaan = "\ue74e";

	public const string IExport = "\ue72d";

	public const string ISelect = "\ue8b0";

	public const string IKnoop = "\ue91f";

	public const string IStaaf = "\ue7ad";

	public const string IOpleg = "\ue81e";

	public const string ILast = "\ue74b";

	public const string IWeg = "\ue74d";

	public const string IUndo = "\ue7a7";

	public const string IRedo = "\ue7a6";

	public const string I3D = "\ue7f8";

	public const string IBeeld = "\ue7b3";

	public const string IPassend = "\ue740";

	public const string IOplossen = "\ue768";

	public const string IEis = "\ue73e";

	public const string IProject = "\ue8f1";

	public const string IInfo = "\ue946";

	public const string IWaarsch = "\ue7ba";

	public const string IKruis = "\ue711";

	public const string IRekenen = "\ue8ef";

	public const string IProfiel = "\ue8b9";

	public const string ITabel = "\ue80a";

	public const string ILabel = "\ue8ec";

	public const string IKleur = "\ue790";

	public const string IRapport = "\ue8a5";

	public const string IHome = "\ue80f";

	public const string IAuto = "\ue945";

	public const string ISym = "\ue8ab";

	public const string IInstel = "\ue713";

	public const string ILab = "\ue9d9";

	public const string IPlaat = "\ue7c3";

	public const string IFoto = "\ue91b";

	public const string IDoorbuig = "\ue8ad";

	public const string INaam = "\ue8ac";

	public const string IGenerator = "\ue8fd";

	public const string IZoek = "\ue721";

	public const string IPlay = "\ue768";

	public const string IPauze = "\ue769";

	private static readonly ControlTemplate PlatKnop = Plat(typeof(Button));

	private static readonly ControlTemplate PlatAccent = Plat(typeof(Button), accent: true);

	private static readonly ControlTemplate PlatToggle = Plat(typeof(ToggleButton));

	private static ControlTemplate Plat(Type type, bool accent = false)
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border), "bd");
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6.0));
		frameworkElementFactory.SetBinding(Border.BackgroundProperty, new Binding("Background")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.PaddingProperty, new Binding("Padding")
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
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetBinding(FrameworkElement.HorizontalAlignmentProperty, new Binding("HorizontalContentAlignment")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		ControlTemplate controlTemplate = new ControlTemplate(type)
		{
			VisualTree = frameworkElementFactory
		};
		Trigger trigger = new Trigger
		{
			Property = UIElement.IsMouseOverProperty,
			Value = true
		};
		trigger.Setters.Add(new Setter(Border.BackgroundProperty, accent ? AccentDonker : Hover, "bd"));
		controlTemplate.Triggers.Add(trigger);
		Trigger trigger2 = new Trigger
		{
			Property = ButtonBase.IsPressedProperty,
			Value = true
		};
		trigger2.Setters.Add(new Setter(Border.BackgroundProperty, accent ? Kleuren.B("#173f9e") : Druk, "bd"));
		controlTemplate.Triggers.Add(trigger2);
		if (type == typeof(ToggleButton))
		{
			Trigger trigger3 = new Trigger
			{
				Property = ToggleButton.IsCheckedProperty,
				Value = true
			};
			trigger3.Setters.Add(new Setter(Border.BackgroundProperty, AccentZacht, "bd"));
			trigger3.Setters.Add(new Setter(Border.BorderBrushProperty, Accent, "bd"));
			controlTemplate.Triggers.Add(trigger3);
		}
		Trigger trigger4 = new Trigger
		{
			Property = UIElement.IsEnabledProperty,
			Value = false
		};
		trigger4.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
		controlTemplate.Triggers.Add(trigger4);
		return controlTemplate;
	}

	private static UIElement Inhoud(string glyph, string tekst, bool groot, Brush? kleur)
	{
		return new StackPanel
		{
			Orientation = (groot ? Orientation.Vertical : Orientation.Horizontal),
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = glyph,
					FontFamily = Iconen,
					FontSize = (groot ? 21 : 14),
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					Foreground = (kleur ?? Accent),
					Margin = (groot ? new Thickness(0.0, 2.0, 0.0, 4.0) : new Thickness(0.0, 0.0, 7.0, 0.0))
				},
				(UIElement)new TextBlock
				{
					Text = tekst,
					FontSize = (groot ? 11.5 : 12.0),
					TextAlignment = TextAlignment.Center,
					TextWrapping = TextWrapping.Wrap,
					MaxWidth = (groot ? 80 : 180),
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					Foreground = ((kleur == null) ? Kleuren.Tekst : Brushes.White)
				}
			}
		};
	}

	public static Button Knop(string glyph, string tekst, string tip, Action actie, bool groot = true, bool accent = false)
	{
		Button button = new Button
		{
			Template = (accent ? PlatAccent : PlatKnop),
			Background = (accent ? Accent : Brushes.Transparent),
			BorderBrush = Brushes.Transparent,
			BorderThickness = new Thickness(1.0),
			Padding = (groot ? new Thickness(8.0, 4.0, 8.0, 4.0) : new Thickness(6.0, 3.0, 8.0, 3.0)),
			Margin = new Thickness(1.0),
			MinWidth = (groot ? 60 : 0),
			Content = Inhoud(glyph, tekst, groot, accent ? Brushes.White : null),
			ToolTip = tip,
			Cursor = Cursors.Hand,
			HorizontalContentAlignment = (groot ? HorizontalAlignment.Center : HorizontalAlignment.Left)
		};
		ToolTipService.SetInitialShowDelay(button, 300);
		button.Click += (object _, RoutedEventArgs _) =>
		{
			actie();
		};
		return button;
	}

	public static ToggleButton Schakel(string glyph, string tekst, string tip, Action actie, bool groot = true)
	{
		ToggleButton toggleButton = new ToggleButton
		{
			Template = PlatToggle,
			Background = Brushes.Transparent,
			BorderBrush = Brushes.Transparent,
			BorderThickness = new Thickness(1.0),
			Padding = (groot ? new Thickness(8.0, 4.0, 8.0, 4.0) : new Thickness(6.0, 3.0, 8.0, 3.0)),
			Margin = new Thickness(1.0),
			MinWidth = (groot ? 60 : 0),
			Content = Inhoud(glyph, tekst, groot, null),
			ToolTip = tip,
			Cursor = Cursors.Hand,
			HorizontalContentAlignment = (groot ? HorizontalAlignment.Center : HorizontalAlignment.Left)
		};
		ToolTipService.SetInitialShowDelay(toggleButton, 300);
		toggleButton.Click += (object _, RoutedEventArgs _) =>
		{
			actie();
		};
		return toggleButton;
	}

	public static Button Tekstknop(string tekst, Action actie, bool accent = false, double breedte = 96.0)
	{
		Button button = new Button();
		button.Template = (accent ? PlatAccent : PlatKnop);
		button.Background = (accent ? Accent : PaneelZacht);
		button.BorderBrush = (accent ? Accent : Rand);
		button.BorderThickness = new Thickness(1.0);
		button.Padding = new Thickness(12.0, 6.0, 12.0, 6.0);
		button.Margin = new Thickness(4.0, 0.0, 0.0, 0.0);
		button.MinWidth = breedte;
		button.Content = new TextBlock
		{
			Text = tekst,
			Foreground = (accent ? Brushes.White : Kleuren.Tekst),
			FontWeight = (accent ? FontWeights.SemiBold : FontWeights.Normal)
		};
		button.Cursor = Cursors.Hand;
		button.HorizontalContentAlignment = HorizontalAlignment.Center;
		button.Click += (object _, RoutedEventArgs _) =>
		{
			actie();
		};
		return button;
	}

	public static Border Groep(string titel, params UIElement[] knoppen)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		foreach (UIElement element in knoppen)
		{
			stackPanel.Children.Add(element);
		}
		DockPanel dockPanel = new DockPanel();
		TextBlock element2 = new TextBlock
		{
			Text = titel.ToUpperInvariant(),
			FontSize = 9.5,
			FontWeight = FontWeights.SemiBold,
			Foreground = TekstZacht,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
		};
		DockPanel.SetDock(element2, Dock.Bottom);
		dockPanel.Children.Add(element2);
		dockPanel.Children.Add(stackPanel);
		return new Border
		{
			Child = dockPanel,
			BorderBrush = Rand,
			BorderThickness = new Thickness(0.0, 0.0, 1.0, 0.0),
			Padding = new Thickness(6.0, 2.0, 6.0, 2.0)
		};
	}

	public static StackPanel Stapel(params UIElement[] knoppen)
	{
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		foreach (UIElement element in knoppen)
		{
			stackPanel.Children.Add(element);
		}
		return stackPanel;
	}

	public static StackPanel Keuze(string label, IEnumerable<string> items, string start, Action<string> zet, string tip, double breedte = 120.0)
	{
		ComboBox cb = new ComboBox
		{
			ItemsSource = items.ToList(),
			SelectedItem = start,
			Width = breedte,
			Margin = new Thickness(0.0, 1.0, 0.0, 0.0),
			ToolTip = tip
		};
		if (cb.SelectedItem == null)
		{
			cb.SelectedIndex = 0;
		}
		cb.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			if (cb.SelectedItem is string obj)
			{
				zet(obj);
			}
		};
		return new StackPanel
		{
			Margin = new Thickness(4.0, 2.0, 4.0, 2.0),
			VerticalAlignment = VerticalAlignment.Center,
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = label,
					FontSize = 11.0,
					Foreground = TekstZacht
				},
				(UIElement)cb
			}
		};
	}

	public static Border Kaart(UIElement inhoud, Brush? achtergrond = null, Brush? rand = null)
	{
		return new Border
		{
			Child = inhoud,
			Background = (achtergrond ?? Paneel),
			BorderBrush = (rand ?? Rand),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
	}

	public static TextBlock Kop(string tekst, double grootte = 14.0)
	{
		return new TextBlock
		{
			Text = tekst,
			FontSize = grootte,
			FontWeight = FontWeights.SemiBold,
			Foreground = Kleuren.Tekst,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
	}

	public static TextBlock Zacht(string tekst)
	{
		return new TextBlock
		{
			Text = tekst,
			Foreground = TekstZacht,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
	}

	public static UIElement Sectie(string titel)
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 6.0)
		};
		TextBlock element = new TextBlock
		{
			Text = titel.ToUpperInvariant(),
			FontSize = 10.5,
			FontWeight = FontWeights.SemiBold,
			Foreground = TekstZacht,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		dockPanel.Children.Add(element);
		dockPanel.Children.Add(new Border
		{
			Height = 1.0,
			Background = Rand,
			VerticalAlignment = VerticalAlignment.Center
		});
		return dockPanel;
	}

	public static Border Badge(string tekst, Brush voor, Brush achter)
	{
		return new Border
		{
			Child = new TextBlock
			{
				Text = tekst,
				Foreground = voor,
				FontSize = 11.0,
				FontWeight = FontWeights.SemiBold
			},
			Background = achter,
			CornerRadius = new CornerRadius(9.0),
			Padding = new Thickness(8.0, 1.0, 8.0, 2.0),
			Margin = new Thickness(0.0, 0.0, 4.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	public static void Toepassen(FrameworkElement root)
	{
		Style style = new Style(typeof(TabItem));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10.0, 4.0, 10.0, 4.0)));
		root.Resources[typeof(TabItem)] = style;
		Style style2 = new Style(typeof(TextBox));
		style2.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(5.0, 3.0, 5.0, 3.0)));
		style2.Setters.Add(new Setter(Control.BorderBrushProperty, Rand));
		root.Resources[typeof(TextBox)] = style2;
		Style style3 = new Style(typeof(ListViewItem));
		style3.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(2.0, 3.0, 2.0, 3.0)));
		root.Resources[typeof(ListViewItem)] = style3;
	}
}
