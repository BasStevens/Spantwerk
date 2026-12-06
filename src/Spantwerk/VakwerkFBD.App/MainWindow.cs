using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.IO;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Solver;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public class MainWindow : Window
{
	private record StukRegel(string Profiel, string Materiaal, int Aantal, double Lengte, double Massa);

	private Truss _t = new Truss
	{
		Title = "New 2D truss"
	};

	private TrussResult? _r;

	private DesignResult? _design;

	private Dictionary<Member, string> _labels = new Dictionary<Member, string>();

	private string? _pad;

	private bool _gewijzigd;

	private bool _toon3D;

	private readonly List<string> _undo = new List<string>();

	private readonly List<string> _redo = new List<string>();

	private Materiaal _mat = Materialen.Get("Staal DC01 (project)");

	private readonly AnalysisSettings _as = new AnalysisSettings();

	private readonly OptimizerSettings _os = new OptimizerSettings();

	private readonly TrussCanvas2D _canvas = new TrussCanvas2D();

	private readonly View3D _view3d = new View3D();

	private readonly ContentControl _midden = new ContentControl();

	private readonly ListView _knopen;

	private readonly ListView _staven;

	private readonly ListView _reacties;

	private readonly ListView _eisen;

	private readonly ListView _profielen;

	private readonly StackPanel _eigenschappen = new StackPanel
	{
		Margin = new Thickness(12.0, 10.0, 12.0, 10.0)
	};

	private readonly StackPanel _samenvatting = new StackPanel();

	private readonly StackPanel _profielSamenvatting = new StackPanel();

	private readonly Border _eisBanner = new Border
	{
		CornerRadius = new CornerRadius(8.0),
		Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
		Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
	};

	private readonly TextBlock _status = new TextBlock
	{
		Text = "Ready"
	};

	private readonly TextBlock _modelInfo = new TextBlock
	{
		Foreground = Stijl.TekstZacht
	};

	private readonly TextBlock _positie = new TextBlock
	{
		Foreground = Stijl.TekstZacht
	};

	private readonly TextBlock _kopTitel = new TextBlock
	{
		Foreground = Stijl.KopbalkTekst,
		FontSize = 13.0,
		VerticalAlignment = VerticalAlignment.Center,
		Margin = new Thickness(14.0, 0.0, 0.0, 0.0),
		Opacity = 0.85
	};

	private readonly TextBox _info = new TextBox
	{
		IsReadOnly = true,
		FontFamily = new FontFamily("Consolas"),
		TextWrapping = TextWrapping.Wrap,
		BorderThickness = new Thickness(0.0),
		Padding = new Thickness(8.0)
	};

	private readonly TabControl _tabs = new TabControl
	{
		Margin = new Thickness(0.0, 6.0, 6.0, 6.0)
	};

	private readonly Dictionary<EditMode, ToggleButton> _modeKnoppen = new Dictionary<EditMode, ToggleButton>();

	private readonly Grid _root = new Grid();

	private WelcomeScreen? _welkom;

	private TabItem _tabResultaten;

	private TabItem _tabProfielen;

	private TabItem _tabEisen;

	private TabItem _tabInfo;

	private readonly DispatcherTimer _anim = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33.0)
	};

	private DateTime _animStart;

	private bool? _startMetWelkom;

	private static readonly string[] Vormen = new string[6] { "strip", "hoek", "U", "koker", "2L", "2U" };

	private static readonly string[] SoortenStaal = new string[4] { "all (CHS, SHS, RHS)", "round tube only (CHS)", "square hollow only (SHS)", "rectangular hollow only (RHS)" };

	private static readonly string[] SoortenPlaat = new string[2] { "boxes only (closed)", "boxes, U and L (open sections too)" };

	private bool _uitlegGetoond;

	private ToggleButton _knop3D;

	private ToggleButton _knopSym;

	private ToggleButton _knopAuto;

	private ToggleButton _knopDoorbuig;

	private ToggleButton _knopAnim;

	private static readonly string[] SnapKeuzes = new string[7] { "Auto", "1 mm", "5 mm", "10 mm", "25 mm", "50 mm", "100 mm" };

	private static readonly string[] KleurKeuzes = new string[4] { "Utilisation", "Force", "Material", "Plain" };

	private static readonly string[] AchtergrondKeuzes = new string[7] { "Workshop", "Greenhouse", "Quay", "Sky", "Blueprint", "Grid", "Image" };

	private static readonly string[] SchaalKeuzes = new string[6] { "Auto", "1× (true)", "10×", "50×", "100×", "200×" };

	public MainWindow()
	{
		Width = 1500.0;
		Height = 920.0;
		MinWidth = 1050.0;
		MinHeight = 660.0;
		WindowStartupLocation = WindowStartupLocation.CenterScreen;
		Background = Stijl.Venster;
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 12.5;
		Icon = AppInfo.Icoon;
		Stijl.Toepassen(this);
		_knopen = Lijst(Tekstkolom("Node", "Naam", 56.0), Tekstkolom("x [mm]", "X", 64.0), Tekstkolom("y [mm]", "Y", 64.0), Tekstkolom("z [mm]", "Z", 54.0), Tekstkolom("Support / load", "Extra", 130.0));
		_staven = Lijst(Tekstkolom("Member", "Naam", 58.0), Tekstkolom("Nodes", "Knopen", 76.0), Tekstkolom("L [mm]", "Lengte", 60.0), Kleurkolom("N [kN]", "N", "Kleur", 70.0), Kleurkolom("Type", "Soort", "Kleur", 92.0));
		_reacties = Lijst(Tekstkolom("Reaction", "Reactie", 96.0), Tekstkolom("Node", "Knoop", 70.0), Tekstkolom("Value [kN]", "Waarde", 96.0));
		_eisen = Lijst(Kleurkolom("", "Status", "Kleur", 28.0), Tekstkolom("Requirement", "Eis", 170.0), Tekstkolom("Details", "Toelichting", 420.0));
		_profielen = Lijst(Tekstkolom("Member", "Staaf", 58.0), Tekstkolom("Profile", "Profiel", 126.0), Tekstkolom("Metal", "Materiaal", 72.0), Tekstkolom("N [kN]", "N", 62.0), Kleurkolom("Util.", "Benut", "Kleur", 54.0), Tekstkolom("Governing", "Maatgevend", 170.0), Tekstkolom("Mass [g]", "Massa", 60.0));
		DockPanel dockPanel = new DockPanel();
		Border element = MaakKopbalk();
		DockPanel.SetDock(element, Dock.Top);
		dockPanel.Children.Add(element);
		Border element2 = MaakLint();
		DockPanel.SetDock(element2, Dock.Top);
		dockPanel.Children.Add(element2);
		StatusBar statusBar = new StatusBar
		{
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(0.0, 1.0, 0.0, 0.0),
			Padding = new Thickness(6.0, 1.0, 6.0, 1.0)
		};
		statusBar.Items.Add(new StatusBarItem
		{
			Content = _status
		});
		statusBar.Items.Add(new Separator());
		statusBar.Items.Add(new StatusBarItem
		{
			Content = _modelInfo
		});
		statusBar.Items.Add(new Separator());
		statusBar.Items.Add(new StatusBarItem
		{
			Content = _positie
		});
		DockPanel.SetDock(statusBar, Dock.Bottom);
		dockPanel.Children.Add(statusBar);
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(300.0),
					MinWidth = 220.0
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = new GridLength(470.0),
					MinWidth = 280.0
				}
			}
		};
		UIElement element3 = MaakLinks();
		Grid.SetColumn(element3, 0);
		grid.Children.Add(element3);
		grid.Children.Add(Splitter(1));
		Border element4 = new Border
		{
			Child = _midden,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			Margin = new Thickness(0.0, 6.0, 0.0, 6.0),
			Background = Kleuren.Achtergrond,
			CornerRadius = new CornerRadius(8.0),
			ClipToBounds = true
		};
		Grid.SetColumn(element4, 2);
		grid.Children.Add(element4);
		grid.Children.Add(Splitter(3));
		MaakTabs();
		Grid.SetColumn(_tabs, 4);
		grid.Children.Add(_tabs);
		dockPanel.Children.Add(grid);
		_root.Children.Add(dockPanel);
		Content = _root;
		AppSettings current = AppSettings.Current;
		_canvas.Backdrop = ((!Enum.TryParse<Backdrop>(current.Backdrop, out var result)) ? Backdrop.Workshop : result);
		_view3d.Backdrop = _canvas.Backdrop;
		_view3d.Joints = _as.Connections;
		_canvas.ColorBy = (_view3d.ColorBy = (Enum.TryParse<ColorMode>(current.ColorMode, out var result2) ? result2 : ColorMode.Utilisation));
		_canvas.AutoConnect = current.AutoConnect;
		_canvas.Symmetry = current.Symmetry;
		ZetSnap(current.Snap);
		LaadAchtergrondAfbeelding();
		_midden.Content = _canvas;
		_canvas.BeforeChange += Snapshot;
		_canvas.Changed += (string msg) =>
		{
			NaWijziging(msg);
		};
		_canvas.SupportRequested += DlgOplegging;
		_canvas.LoadRequested += DlgBelasting;
		_canvas.StatusText += (string st) =>
		{
			_positie.Text = st;
		};
		_canvas.SelectionChanged += VernieuwEigenschappen;
		_knopen.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			if (_knopen.SelectedItem is KnoopRij knoopRij && knoopRij.Naam != _canvas.SelectedNode)
			{
				_canvas.SelectNode(knoopRij.Naam);
			}
		};
		_knopen.MouseDoubleClick += (object _, MouseButtonEventArgs _) =>
		{
			if (_knopen.SelectedItem is KnoopRij knoopRij)
			{
				DlgKnoopBewerken(knoopRij.Naam);
			}
		};
		_staven.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			SelecteerUitLijst((_staven.SelectedItem is StaafRij staafRij) ? staafRij.Naam : null);
		};
		_profielen.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			SelecteerUitLijst((_profielen.SelectedItem is ProfielRij profielRij) ? profielRij.Staaf : null);
		};
		_anim.Tick += (object? _, EventArgs _) =>
		{
			AnimatieStap();
		};
		if (Lang.Dutch)
		{
			DependencyPropertyDescriptor dependencyPropertyDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
			TextBlock[] array = new TextBlock[2] { _status, _modelInfo };
			foreach (TextBlock tb in array)
			{
				dependencyPropertyDescriptor.AddValueChanged(tb, (object? _, EventArgs _) =>
				{
					string text = Lang.T(tb.Text);
					if (text != tb.Text)
					{
						tb.Text = text;
					}
				});
			}
		}
		PreviewKeyDown += Toetsen;
		ZetModel(_t, null, "Welcome. Choose a start option, or draw with Node and Member.");
		ZetModus(EditMode.Select);
		TaalKnop.Wissel = WisselTaal;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			if (_startMetWelkom ?? AppSettings.Current.ShowWelcome)
			{
				ToonWelkom();
			}
			else
			{
				ToonUitlegAlsNodig();
			}
		};
	}

	private static GridViewColumn Tekstkolom(string kop, string pad, double breedte)
	{
		return new GridViewColumn
		{
			Header = kop,
			DisplayMemberBinding = new Binding(pad),
			Width = breedte
		};
	}

	private static GridViewColumn Kleurkolom(string kop, string pad, string kleurPad, double breedte)
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(TextBlock));
		frameworkElementFactory.SetBinding(TextBlock.TextProperty, new Binding(pad));
		frameworkElementFactory.SetBinding(TextBlock.ForegroundProperty, new Binding(kleurPad));
		frameworkElementFactory.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
		return new GridViewColumn
		{
			Header = kop,
			Width = breedte,
			CellTemplate = new DataTemplate
			{
				VisualTree = frameworkElementFactory
			}
		};
	}

	private static ListView Lijst(params GridViewColumn[] kolommen)
	{
		GridView gridView = new GridView();
		foreach (GridViewColumn item in kolommen)
		{
			gridView.Columns.Add(item);
		}
		return new ListView
		{
			View = gridView,
			BorderThickness = new Thickness(0.0)
		};
	}

	private static GridSplitter Splitter(int kolom)
	{
		GridSplitter gridSplitter = new GridSplitter
		{
			Width = 6.0,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			ResizeBehavior = GridResizeBehavior.PreviousAndNext,
			Background = Brushes.Transparent
		};
		Grid.SetColumn(gridSplitter, kolom);
		return gridSplitter;
	}

	private Border MaakKopbalk()
	{
		DockPanel dockPanel = new DockPanel
		{
			Height = 42.0
		};
		Image element = new Image
		{
			Source = AppInfo.Icoon,
			Width = 24.0,
			Height = 24.0,
			Margin = new Thickness(12.0, 0.0, 8.0, 0.0)
		};
		dockPanel.Children.Add(element);
		dockPanel.Children.Add(new TextBlock
		{
			Text = "Spantwerk",
			Foreground = Brushes.White,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		});
		dockPanel.Children.Add(new TextBlock
		{
			Text = "  4.2.0",
			Foreground = Stijl.KopbalkTekst,
			Opacity = 0.6,
			FontSize = 11.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
		});
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		stackPanel.Children.Add(Kopknop("\ue80f", "Start screen", "Back to the start screen (templates, simulations, recent files)", ToonWelkom));
		stackPanel.Children.Add(Kopknop("\ue9d9", "Simulation lab", "Test the KUBO / Octatube / Mammoet trusses with different profiles", () =>
		{
			OpenSimLab(null);
		}));
		stackPanel.Children.Add(Kopknop("\ue946", "How it works", "Short guide (can be switched off)", () =>
		{
			ToonUitleg(gevraagd: true);
		}));
		Border border = TaalKnop.Maak(donker: true);
		border.Margin = new Thickness(10.0, 0.0, 4.0, 0.0);
		stackPanel.Children.Add(border);
		DockPanel.SetDock(stackPanel, Dock.Right);
		dockPanel.Children.Add(stackPanel);
		dockPanel.Children.Add(_kopTitel);
		return new Border
		{
			Background = Stijl.Kopbalk,
			Child = dockPanel
		};
		static Button Kopknop(string glyph, string tekst, string tip, Action a)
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
						FontSize = 14.0,
						VerticalAlignment = VerticalAlignment.Center,
						Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
					},
					(UIElement)new TextBlock
					{
						Text = tekst,
						Foreground = Brushes.White,
						VerticalAlignment = VerticalAlignment.Center
					}
				}
			};
			button.ToolTip = tip;
			button.Background = Brushes.Transparent;
			button.BorderThickness = new Thickness(0.0);
			button.Padding = new Thickness(10.0, 4.0, 10.0, 4.0);
			button.Margin = new Thickness(2.0, 6.0, 2.0, 6.0);
			button.Cursor = Cursors.Hand;
			button.Template = HeaderTemplate();
			button.Click += (object _, RoutedEventArgs _) =>
			{
				a();
			};
			return button;
		}
	}

	private static ControlTemplate HeaderTemplate()
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border), "bd");
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6.0));
		frameworkElementFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
		frameworkElementFactory.SetBinding(Border.PaddingProperty, new Binding("Padding")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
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
		trigger.Setters.Add(new Setter(Border.BackgroundProperty, Kleuren.B("#ffffff", 0.12), "bd"));
		controlTemplate.Triggers.Add(trigger);
		return controlTemplate;
	}

	private UIElement MaakLinks()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(6.0, 6.0, 0.0, 6.0),
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = new GridLength(1.4, GridUnitType.Star),
					MinHeight = 140.0
				},
				new RowDefinition
				{
					Height = GridLength.Auto
				},
				new RowDefinition
				{
					Height = new GridLength(1.0, GridUnitType.Star),
					MinHeight = 120.0
				}
			}
		};
		Border element = new Border
		{
			Child = new ScrollViewer
			{
				Content = _eigenschappen,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			},
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0)
		};
		grid.Children.Add(element);
		GridSplitter element2 = new GridSplitter
		{
			Height = 6.0,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			ResizeDirection = GridResizeDirection.Rows,
			Background = Brushes.Transparent
		};
		Grid.SetRow(element2, 1);
		grid.Children.Add(element2);
		DockPanel dockPanel = new DockPanel();
		TextBlock element3 = new TextBlock
		{
			Text = "Nodes  (double-click to edit)",
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(12.0, 9.0, 12.0, 4.0)
		};
		DockPanel.SetDock(element3, Dock.Top);
		dockPanel.Children.Add(element3);
		dockPanel.Children.Add(_knopen);
		Border element4 = new Border
		{
			Child = dockPanel,
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0),
			ClipToBounds = true
		};
		Grid.SetRow(element4, 2);
		grid.Children.Add(element4);
		return grid;
	}

	private void MaakTabs()
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(8.0)
		};
		DockPanel.SetDock(_samenvatting, Dock.Top);
		dockPanel.Children.Add(_samenvatting);
		TextBlock element = new TextBlock
		{
			Text = "Support reactions",
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(2.0, 8.0, 2.0, 4.0)
		};
		DockPanel.SetDock(_reacties, Dock.Bottom);
		_reacties.MaxHeight = 170.0;
		dockPanel.Children.Add(_reacties);
		DockPanel.SetDock(element, Dock.Bottom);
		dockPanel.Children.Add(element);
		dockPanel.Children.Add(_staven);
		_tabResultaten = new TabItem
		{
			Header = "Results",
			Content = dockPanel
		};
		_tabProfielen = new TabItem
		{
			Header = "Members & profiles",
			Content = MaakProfielTab()
		};
		DockPanel dockPanel2 = new DockPanel
		{
			Margin = new Thickness(8.0)
		};
		DockPanel.SetDock(_eisBanner, Dock.Top);
		dockPanel2.Children.Add(_eisBanner);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		stackPanel.Children.Add(Stijl.Knop("\ue73e", "Check again", "Check the model against the project requirements", EisenToetsen, groot: false));
		stackPanel.Children.Add(Stijl.Knop("\ue7ad", "Edit dimensions...", "Enter the dimensions of the test rig (mm)", DlgEisenAanpassen, groot: false));
		DockPanel.SetDock(stackPanel, Dock.Top);
		dockPanel2.Children.Add(stackPanel);
		dockPanel2.Children.Add(_eisen);
		_tabEisen = new TabItem
		{
			Header = "Requirements",
			Content = dockPanel2
		};
		_tabInfo = new TabItem
		{
			Header = "Info",
			Content = new ScrollViewer
			{
				Content = _info,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			}
		};
		TabItem[] array = new TabItem[4] { _tabResultaten, _tabProfielen, _tabEisen, _tabInfo };
		foreach (TabItem newItem in array)
		{
			_tabs.Items.Add(newItem);
		}
	}

	private UIElement MaakProfielTab()
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(8.0)
		};
		DockPanel.SetDock(_profielSamenvatting, Dock.Top);
		dockPanel.Children.Add(_profielSamenvatting);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		wrapPanel.Children.Add(Stijl.Knop("\ue945", "Optimize (F6)", "Find the lightest profile for every member (steel and aluminium, all shapes)", DlgOptimaliseer, groot: false));
		wrapPanel.Children.Add(Stijl.Knop("\ue8b9", "Same profile for all...", "Give every member the same profile", () =>
		{
			DlgProfielToewijzen(null);
		}, groot: false));
		wrapPanel.Children.Add(Stijl.Knop("\ue7c3", "Cutting plan", "Strips on the sheets (nesting) and cutting list", ToonSnijplan, groot: false));
		DockPanel.SetDock(wrapPanel, Dock.Top);
		dockPanel.Children.Add(wrapPanel);
		dockPanel.Children.Add(_profielen);
		return dockPanel;
	}

	private void SelecteerUitLijst(string? label)
	{
		if (label == null)
		{
			return;
		}
		Member key = _labels.FirstOrDefault((KeyValuePair<Member, string> kv) => kv.Value == label).Key;
		Member? member = _t.FindMember(key.A ?? "", key.B ?? "");
		if (member.HasValue)
		{
			Member valueOrDefault = member.GetValueOrDefault();
			if (_canvas.SelectedMember != valueOrDefault)
			{
				_canvas.SelectMember(valueOrDefault);
			}
		}
	}

	private static TextBox Invoer(string tekst)
	{
		return new TextBox
		{
			Text = tekst,
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		};
	}

	private static Grid Rijen(params (string label, UIElement veld)[] rijen)
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 2.0, 0.0, 8.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(104.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		for (int i = 0; i < rijen.Length; i++)
		{
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			TextBlock element = new TextBlock
			{
				Text = rijen[i].label,
				VerticalAlignment = VerticalAlignment.Center,
				Foreground = Stijl.TekstZacht,
				Margin = new Thickness(0.0, 2.0, 4.0, 2.0)
			};
			Grid.SetRow(element, i);
			grid.Children.Add(element);
			Grid.SetRow(rijen[i].veld, i);
			Grid.SetColumn(rijen[i].veld, 1);
			grid.Children.Add(rijen[i].veld);
		}
		return grid;
	}

	private static string Mm(double m)
	{
		return (m * 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
	}

	private void VernieuwEigenschappen()
	{
		StackPanel eigenschappen = _eigenschappen;
		eigenschappen.Children.Clear();
		string selectedNode = _canvas.SelectedNode;
		if (selectedNode != null && _t.HasNode(selectedNode))
		{
			EigenschappenKnoop(eigenschappen, selectedNode);
			return;
		}
		Member? selectedMember = _canvas.SelectedMember;
		if (selectedMember.HasValue)
		{
			Member valueOrDefault = selectedMember.GetValueOrDefault();
			selectedMember = _t.FindMember(valueOrDefault.A, valueOrDefault.B);
			if (selectedMember.HasValue)
			{
				Member valueOrDefault2 = selectedMember.GetValueOrDefault();
				EigenschappenStaaf(eigenschappen, valueOrDefault2);
				return;
			}
		}
		eigenschappen.Children.Add(Stijl.Kop("Properties", 15.0));
		eigenschappen.Children.Add(Stijl.Zacht("Click a node or a member in the drawing to see and change its data here."));
		eigenschappen.Children.Add(Stijl.Sectie("Model"));
		Determinacy determinacy = _t.GetDeterminacy();
		eigenschappen.Children.Add(Rijen(("Title", new TextBlock
		{
			Text = _t.Title,
			TextWrapping = TextWrapping.Wrap
		}), ("Type", new TextBlock
		{
			Text = ((_t.Dim == 2) ? "2D truss" : "3D truss")
		}), ("Nodes", new TextBlock
		{
			Text = determinacy.Nodes.ToString()
		}), ("Members", new TextBlock
		{
			Text = determinacy.Members.ToString()
		}), ("Stability", new TextBlock
		{
			Text = determinacy.Text,
			TextWrapping = TextWrapping.Wrap,
			Foreground = ((determinacy.Degree < 0) ? Stijl.Fout : Kleuren.Tekst)
		}), ("Safety factor", new TextBlock
		{
			Text = $"{_as.SafetyFactor:0.##}  (dynamic × {_as.DynamicFactor:0.##}, self-weight {(_as.IncludeSelfWeight ? "on" : "off")})",
			TextWrapping = TextWrapping.Wrap
		})));
		WrapPanel wrapPanel = new WrapPanel();
		wrapPanel.Children.Add(Stijl.Knop("\ue713", "Loads & safety...", "Safety factor, dynamic factor, self-weight, deflection limit, bolts", DlgInstellingen, groot: false));
		wrapPanel.Children.Add(Stijl.Knop("\ue8ac", "Tidy node names", "Rename nodes logically: S = support, T = top chord, B = bottom chord", HernoemKnopen, groot: false));
		eigenschappen.Children.Add(wrapPanel);
		eigenschappen.Children.Add(Stijl.Sectie("Member names"));
		eigenschappen.Children.Add(Stijl.Zacht("TC = top chord, BC = bottom chord, V = vertical, D = diagonal, LG = support leg; in 3D also C = chord, P = purlin, X = bracing. Numbered from left to right."));
	}

	private void EigenschappenKnoop(StackPanel p, string n)
	{
		Vec3 vec = _t.P(n);
		p.Children.Add(Stijl.Kop("Node " + n, 15.0));
		TextBox naam = Invoer(n);
		TextBox ex = Invoer(Mm(vec.X));
		TextBox ey = Invoer(Mm(vec.Y));
		TextBox ez = Invoer(Mm(vec.Z));
		List<string> list = new List<string> { "(none)" };
		list.AddRange(Supports.Table(_t.Dim).Keys.Select(Tr.Support));
		ComboBox opl = new ComboBox
		{
			ItemsSource = list,
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		};
		opl.SelectedItem = (_t.SupportsByNode.TryGetValue(n, out string value) ? Tr.Support(value) : "(none)");
		_t.Loads.TryGetValue(n, out var value2);
		TextBox fx = Invoer(InvoerVenster.Tekst(Math.Round(value2.X, 6)));
		TextBox fy = Invoer(InvoerVenster.Tekst(Math.Round(value2.Y, 6)));
		TextBox fz = Invoer(InvoerVenster.Tekst(Math.Round(value2.Z, 6)));
		List<(string, UIElement)> list2 = new List<(string, UIElement)>
		{
			("Name", naam),
			("x [mm]", ex),
			("y [mm]", ey)
		};
		if (_t.Dim == 3)
		{
			list2.Add(("z [mm]", ez));
		}
		list2.Add(("Support", opl));
		list2.Add(("Fx [kN]", fx));
		list2.Add(("Fy [kN]", fy));
		if (_t.Dim == 3)
		{
			list2.Add(("Fz [kN]", fz));
		}
		p.Children.Add(Rijen(list2.ToArray()));
		p.Children.Add(Stijl.Zacht((_t.Dim == 2) ? "Downward load = negative Fy. 70 kg = 0.687 kN." : "Downward load = negative Fz. 70 kg = 0.687 kN."));
		Dictionary<string, Vec3> dictionary = _r?.Displacements;
		if (dictionary != null && dictionary.TryGetValue(n, out var value3))
		{
			p.Children.Add(Stijl.Zacht($"Displacement: {value3.Length * 1000.0:0.00} mm"));
		}
		if (_canvas.Symmetry)
		{
			string text = _canvas.MirrorOf(n);
			if (text != null && text != n)
			{
				p.Children.Add(Stijl.Zacht("Mirror node: " + text + " (moves along when you drag)."));
			}
		}
		WrapPanel wrapPanel = new WrapPanel();
		wrapPanel.Children.Add(Stijl.Knop("\ue73e", "Apply", "Apply name, position, support and load", () =>
		{
			try
			{
				Vec3 p2 = new Vec3(InvoerVenster.Getal(ex.Text) / 1000.0, InvoerVenster.Getal(ey.Text) / 1000.0, (_t.Dim == 3) ? (InvoerVenster.Getal(ez.Text) / 1000.0) : 0.0);
				double fx2 = InvoerVenster.Getal(fx.Text);
				double fy2 = InvoerVenster.Getal(fy.Text);
				double fz2 = ((_t.Dim == 3) ? InvoerVenster.Getal(fz.Text) : 0.0);
				string text2 = naam.Text.Trim();
				if (text2.Length == 0 || (text2 != n && _t.HasNode(text2)))
				{
					throw new FormatException();
				}
				Snapshot();
				_t.MoveNode(n, p2);
				if (opl.SelectedItem is string text3 && text3 != "(none)")
				{
					_t.AddSupport(n, Tr.SupportKey(text3));
				}
				else
				{
					_t.SupportsByNode.Remove(n);
				}
				_t.AddLoad(n, fx2, fy2, fz2);
				if (text2 != n)
				{
					_t.RenameNodes(new Dictionary<string, string> { [n] = text2 });
				}
				NaWijziging("Node " + text2 + " updated");
				_canvas.SelectNode(text2);
			}
			catch (FormatException)
			{
				Dlg.Show(this, "Enter numbers everywhere (point or comma) and a unique name.", "Node", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}, groot: false));
		wrapPanel.Children.Add(Stijl.Knop("\ue74d", "Delete", "Delete this node and its members (Del)", VerwijderSelectie, groot: false));
		p.Children.Add(wrapPanel);
	}

	private void EigenschappenStaaf(StackPanel p, Member mm)
	{
		string lab = (_labels.TryGetValue(mm, out string value) ? value : mm.ToString());
		p.Children.Add(Stijl.Kop("Member " + lab, 15.0));
		p.Children.Add(Stijl.Zacht($"{Tr.Role(lab)}, from node {mm.A} to {mm.B}"));
		List<(string, UIElement)> list = new List<(string, UIElement)> { ("Length", new TextBlock
		{
			Text = $"{_t.Length(mm) * 1000.0:0.#} mm"
		}) };
		MemberEval memberEval = _design?.Members.FirstOrDefault((MemberEval x) => x.Member == mm);
		if (_r != null && _r.Forces.TryGetValue(mm, out var value2))
		{
			Brush foreground;
			if (value2 > 1E-09)
			{
				foreground = Kleuren.Trek;
			}
			else
			{
				foreground = ((value2 < -1E-09) ? Kleuren.Druk : Kleuren.Nul);
			}
			list.Add(("Force", new TextBlock
			{
				Text = $"{value2:+0.000;-0.000;0.000} kN",
				Foreground = foreground,
				FontWeight = FontWeights.SemiBold
			}));
			list.Add(("Type", new TextBlock
			{
				Text = ((value2 > 1E-09) ? "tension" : ((value2 < -1E-09) ? "compression (buckling!)" : "zero-force member")),
				Foreground = foreground
			}));
		}
		else
		{
			list.Add(("Force", new TextBlock
			{
				Text = "not solved yet (F5)",
				Foreground = Stijl.TekstZacht
			}));
		}
		Profiel profiel = DesignCheck.ProfileOf(_t, mm);
		if (profiel != null)
		{
			Materiaal materiaal = DesignCheck.MaterialOf(profiel, _mat);
			list.Add(("Profile", new TextBlock
			{
				Text = Tr.Profile(profiel.Naam),
				FontWeight = FontWeights.SemiBold
			}));
			list.Add(("Section", new TextBlock
			{
				Text = $"A = {profiel.A:0.0} mm²,  I min = {profiel.Imin:0} mm⁴,  i = {profiel.I:0.0} mm",
				TextWrapping = TextWrapping.Wrap
			}));
			list.Add(("Mass", new TextBlock
			{
				Text = $"{profiel.A * 1E-06 * materiaal.Rho * 1000.0:0.0} g/m  →  {profiel.A * 1E-06 * materiaal.Rho * _t.Length(mm) * 1000.0:0.0} g"
			}));
			if (profiel.Project)
			{
				list.Add(("Flat strip", new TextBlock
				{
					Text = $"{profiel.Strook:0.#} mm wide{((profiel.Pieces > 1) ? " (× 2 pieces)" : "")}"
				}));
			}
			if ((object)memberEval != null && memberEval.HasProfile)
			{
				list.Add(("Utilisation", new TextBlock
				{
					Text = $"{memberEval.Util * 100.0:0} %  ({Tr.Governing(memberEval.Governing)})",
					Foreground = BenutKleur(memberEval.Util),
					FontWeight = FontWeights.SemiBold,
					TextWrapping = TextWrapping.Wrap
				}));
				ToetsResultaat check = memberEval.Check;
				if (check != null)
				{
					list.Add(("Capacity", new TextBlock
					{
						Text = $"{check.Cap:0.00} kN" + (check.Trek ? "" : $"  (λ {check.Lam:0}, χ {check.Chi:0.00})"),
						TextWrapping = TextWrapping.Wrap
					}));
				}
				ConnectionCheck connection = memberEval.Connection;
				if ((object)connection != null)
				{
					list.Add(("Bolts", new TextBlock
					{
						Text = $"{_as.Connections.BoltsPerEnd} × M{_as.Connections.BoltDiameter}: {connection.Capacity:0.00} kN ({connection.Mode}), use {memberEval.UtilConnection * 100.0:0} %",
						TextWrapping = TextWrapping.Wrap
					}));
				}
				if (!double.IsInfinity(memberEval.LoadFactor))
				{
					list.Add(("Fails at", new TextBlock
					{
						Text = $"{memberEval.LoadFactor * (_design?.AppliedLoadKg ?? 0.0):0} kg on the structure"
					}));
				}
			}
		}
		else
		{
			list.Add(("Profile", new TextBlock
			{
				Text = "none yet: choose below or Optimize (F6)",
				Foreground = Stijl.TekstZacht,
				TextWrapping = TextWrapping.Wrap
			}));
		}
		p.Children.Add(Rijen(list.ToArray()));
		p.Children.Add(Stijl.Sectie("Assign profile"));
		string[] vormen = new string[6] { "strip", "hoek", "U", "koker", "2L", "2U" };
		ComboBox vorm = new ComboBox
		{
			ItemsSource = vormen.Select(Tr.ShapeLong).ToList(),
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		};
		ComboBox metaal = new ComboBox
		{
			ItemsSource = new string[2] { "Steel (DC01)", "Aluminium (1050A)" },
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
		};
		TextBox eh = Invoer((profiel != null && profiel.Project) ? InvoerVenster.Tekst(profiel.H) : "20");
		string tekst;
		if (profiel != null && profiel.Project)
		{
			double v;
			if (profiel.Vorm == "2U")
			{
				v = (profiel.B - 2.0) / 2.0;
			}
			else
			{
				string vorm2 = profiel.Vorm;
				bool flag = ((vorm2 == "2L" || vorm2 == "hoek") ? true : false);
				v = (flag ? profiel.H : profiel.B);
			}
			tekst = InvoerVenster.Tekst(v);
		}
		else
		{
			tekst = "15";
		}
		TextBox eb = Invoer(tekst);
		TextBox et = Invoer(InvoerVenster.Tekst((profiel != null && profiel.Project) ? profiel.T : _os.Thickness));
		vorm.SelectedIndex = ((profiel != null && profiel.Project) ? Math.Max(0, Array.IndexOf(vormen, profiel.Vorm)) : 2);
		metaal.SelectedIndex = ((profiel != null && DesignCheck.MaterialOf(profiel, _mat).IsAlu) ? 1 : 0);
		Image afbeelding = new Image
		{
			Height = 74.0,
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		vorm.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			Voorbeeld();
		};
		metaal.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			Voorbeeld();
		};
		eh.TextChanged += (object _, TextChangedEventArgs _) =>
		{
			Voorbeeld();
		};
		eb.TextChanged += (object _, TextChangedEventArgs _) =>
		{
			Voorbeeld();
		};
		et.TextChanged += (object _, TextChangedEventArgs _) =>
		{
			Voorbeeld();
		};
		p.Children.Add(Rijen(("Shape", vorm), ("Metal", metaal), ("h / width [mm]", eh), ("flange b [mm]", eb), ("t [mm]", et)));
		p.Children.Add(afbeelding);
		Voorbeeld();
		WrapPanel wrapPanel = new WrapPanel();
		wrapPanel.Children.Add(Stijl.Knop("\ue73e", "This member", "Give this member the profile", () =>
		{
			Profiel profiel2 = Gekozen();
			if (profiel2 != null)
			{
				Snapshot();
				_t.Profiles[mm] = profiel2.Naam;
				if (_canvas.Symmetry)
				{
					string text = _canvas.MirrorOf(mm.A);
					if (text != null)
					{
						string text2 = _canvas.MirrorOf(mm.B);
						if (text2 != null)
						{
							Member? member = _t.FindMember(text, text2);
							if (member.HasValue)
							{
								Member valueOrDefault = member.GetValueOrDefault();
								_t.Profiles[valueOrDefault] = profiel2.Naam;
							}
						}
					}
				}
				NaProfielWijziging(lab + ": " + Tr.Profile(profiel2.Naam));
				_canvas.SelectMember(mm);
			}
		}, groot: false));
		string rol = new string(lab.TakeWhile(char.IsLetter).ToArray());
		wrapPanel.Children.Add(Stijl.Knop("\ue80a", "All " + rol + " members", "Give every " + Tr.Role(lab) + " this profile", () =>
		{
			Profiel profiel2 = Gekozen();
			if (profiel2 != null)
			{
				Snapshot();
				foreach (KeyValuePair<Member, string> item in _labels.Where((KeyValuePair<Member, string> kv) => new string(kv.Value.TakeWhile(char.IsLetter).ToArray()) == rol))
				{
					_t.Profiles[item.Key] = profiel2.Naam;
				}
				NaProfielWijziging("All " + Tr.Role(lab) + " members: " + Tr.Profile(profiel2.Naam));
				_canvas.SelectMember(mm);
			}
		}, groot: false));
		wrapPanel.Children.Add(Stijl.Knop("\ue74d", "Delete member", "Delete this member (Del)", VerwijderSelectie, groot: false));
		p.Children.Add(wrapPanel);
		Profiel? Gekozen()
		{
			try
			{
				string text = vormen[Math.Max(0, vorm.SelectedIndex)];
				double num = InvoerVenster.Getal(eh.Text);
				double num2 = InvoerVenster.Getal(eb.Text);
				double num3 = InvoerVenster.Getal(et.Text);
				bool flag2 = num <= 2.0 * num3 || num3 <= 0.0;
				if (!flag2)
				{
					bool flag3;
					switch (text)
					{
					case "U":
					case "koker":
					case "2U":
						flag3 = true;
						break;
					default:
						flag3 = false;
						break;
					}
					flag2 = flag3 && num2 <= num3;
				}
				if (flag2)
				{
					throw new FormatException();
				}
				string vorm3 = text;
				double h = num;
				switch (text)
				{
				case "hoek":
				case "2L":
				case "strip":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				return Profielen.Maak(vorm3, h, flag2 ? num : num2, num3, (metaal.SelectedIndex == 1) ? Optimizer.Aluminium : Optimizer.Steel);
			}
			catch (FormatException)
			{
				Dlg.Show(this, "Enter valid sizes: h and b larger than 2 × t.", "Profile", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return null;
			}
		}
		void Voorbeeld()
		{
			string text = vormen[Math.Max(0, vorm.SelectedIndex)];
			afbeelding.Source = Doorsnedebeeld.Maak(text, Lees(eh, 20.0), Lees(eb, 15.0), Lees(et, 2.0), metaal.SelectedIndex == 1);
			TextBox textBox = eb;
			bool isEnabled;
			switch (text)
			{
			case "U":
			case "koker":
			case "2U":
				isEnabled = true;
				break;
			default:
				isEnabled = false;
				break;
			}
			textBox.IsEnabled = isEnabled;
		}
	}

	private static double Lees(TextBox tb, double standaard)
	{
		try
		{
			return InvoerVenster.Getal(tb.Text);
		}
		catch (FormatException)
		{
			return standaard;
		}
	}

	private void ZetModel(Truss t, string? pad, string melding)
	{
		_t = t;
		_r = null;
		_design = null;
		_pad = pad;
		_gewijzigd = false;
		_undo.Clear();
		_redo.Clear();
		_canvas.Truss = t;
		_canvas.Result = null;
		_canvas.Design = null;
		_canvas.SymmetryX = null;
		_canvas.ClearSelection();
		LeesMateriaal();
		StopAnimatie();
		if (t.Dim == 3 && !_toon3D)
		{
			Wissel3D(aan: true);
		}
		if (t.Dim == 2 && _toon3D)
		{
			Wissel3D(aan: false);
		}
		_canvas.FitView();
		Vernieuw(melding, zoom3D: true);
	}

	private void Vernieuw(string? melding = null, bool zoom3D = false)
	{
		Title = "Spantwerk  -  " + _t.Title + (_gewijzigd ? "  *" : "");
		_kopTitel.Text = _t.Title + (_gewijzigd ? "  •" : "");
		_labels = Naming.MemberLabels(_t);
		_knopen.ItemsSource = _t.Nodes.Select((KeyValuePair<string, Vec3> kv) =>
		{
			List<string> list = new List<string>();
			if (_t.SupportsByNode.TryGetValue(kv.Key, out string value))
			{
				list.Add(Tr.Support(value));
			}
			if (_t.Loads.TryGetValue(kv.Key, out var value2))
			{
				list.Add($"{value2.Length:0.###} kN");
			}
			return new KnoopRij(kv.Key, Mm(kv.Value.X), Mm(kv.Value.Y), (_t.Dim == 3) ? Mm(kv.Value.Z) : "", string.Join(", ", list));
		}).ToList();
		VernieuwResultaten();
		VernieuwProfielen();
		VernieuwEisen();
		VernieuwInfo();
		VernieuwEigenschappen();
		Determinacy determinacy = _t.GetDeterminacy();
		_modelInfo.Text = $"{((_t.Dim == 2) ? "2D" : "3D")}  ·  {determinacy.Nodes} nodes  ·  {determinacy.Members} members  ·  {determinacy.Text}";
		_canvas.Result = _r;
		_canvas.Design = _design;
		_canvas.Labels = _labels;
		_canvas.DefaultMaterial = _mat;
		_canvas.InvalidateVisual();
		_view3d.Design = _design;
		_view3d.StandaardMateriaal = _mat;
		if (_toon3D)
		{
			_view3d.Toon(_t, _r, zoom3D);
		}
		if (melding != null)
		{
			_status.Text = melding;
		}
	}

	private UIElement Getalkaart(string titel, string waarde, string sub, Brush kleur)
	{
		Border border = Stijl.Kaart(new StackPanel
		{
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = titel,
					Foreground = Stijl.TekstZacht,
					FontSize = 11.0
				},
				(UIElement)new TextBlock
				{
					Text = waarde,
					Foreground = kleur,
					FontSize = 18.0,
					FontWeight = FontWeights.SemiBold
				},
				(UIElement)new TextBlock
				{
					Text = sub,
					Foreground = Stijl.TekstZacht,
					FontSize = 10.5,
					TextTrimming = TextTrimming.CharacterEllipsis
				}
			}
		});
		border.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
		border.Padding = new Thickness(10.0, 7.0, 10.0, 7.0);
		return border;
	}

	private static string Gram(double kg)
	{
		if (kg < 10.0)
		{
			return $"{kg * 1000.0:0} g";
		}
		return $"{kg:0.0} kg";
	}

	private void VernieuwResultaten()
	{
		_samenvatting.Children.Clear();
		if (_r == null)
		{
			_staven.ItemsSource = null;
			_reacties.ItemsSource = null;
			_samenvatting.Children.Add(Stijl.Kaart(Stijl.Zacht((_t.NodeCount == 0) ? "No model yet. Choose a template on the start screen or draw one yourself." : "Not solved yet. Press Solve (F5) to see member forces, reactions and deflection.")));
			return;
		}
		TrussResult r = _r;
		_staven.ItemsSource = _t.Members.Where((Member m) => r.Forces.ContainsKey(m)).OrderBy((Member m) => (!_labels.TryGetValue(m, out string value)) ? "" : value, StringComparer.Ordinal).Select((Member m) =>
		{
			double num = r.Forces[m];
			Brush kleur = ((num > 1E-09) ? Kleuren.Trek : ((num < -1E-09) ? Kleuren.Druk : Kleuren.Nul));
			string naam = (_labels.TryGetValue(m, out string value) ? value : m.ToString());
			string knopen = m.A + "-" + m.B;
			string lengte = (_t.Length(m) * 1000.0).ToString("0", CultureInfo.InvariantCulture);
			string n = num.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture);
			string s = ((num > 1E-09) ? "tension" : ((num < -1E-09) ? "compression" : "zero"));
			return new StaafRij(naam, knopen, lengte, n, Lang.T(s), kleur);
		})
			.ToList();
		_reacties.ItemsSource = r.Reactions.Select((Reaction x) => new ReactieRij(x.Label, x.Node, x.Value.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture))).ToList();
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3
		};
		DesignResult design = _design;
		if (design != null && design.Members.Any((MemberEval x) => x.HasProfile))
		{
			uniformGrid.Children.Add(Getalkaart("Structure mass", Gram(design.TotalMass), "members " + Gram(design.MemberMass) + " + joints " + Gram(design.ConnectionMass), Kleuren.Tekst));
			uniformGrid.Children.Add(Getalkaart("Predicted failure load", double.IsInfinity(design.FailureLoadKg) ? "-" : $"{design.FailureLoadKg:0} kg", ((object)design.FirstToFail == null) ? "" : $"first: {design.FirstToFail.Label} ({Tr.Governing(design.FirstToFail.Governing)})", (design.FailureLoadKg >= design.AppliedLoadKg * _as.SafetyFactor) ? Stijl.Goed : Stijl.Fout));
			uniformGrid.Children.Add(Getalkaart("Efficiency", $"{design.Efficiency:0}×", "carried load / own weight", Stijl.Accent));
			uniformGrid.Children.Add(Getalkaart("Highest utilisation", $"{design.MaxUtil * 100.0:0} %", ((object)design.Critical == null) ? "" : $"{design.Critical.Label}, SF {_as.SafetyFactor:0.##}", BenutKleur(design.MaxUtil)));
			uniformGrid.Children.Add(Getalkaart("Deflection at load", $"{design.LoadPointDeflectionMm:0.00} mm", $"limit {_as.MaxDeflectionMm:0} mm, max {design.MaxDeflectionMm:0.00} mm", design.DeflectionOk ? Stijl.Goed : Stijl.Fout));
			uniformGrid.Children.Add(Getalkaart("Working load", double.IsInfinity(design.WorkingLoadKg) ? "-" : $"{design.WorkingLoadKg:0} kg", $"failure load / SF {_as.SafetyFactor:0.##}", Kleuren.Tekst));
		}
		else
		{
			KeyValuePair<Member, double> keyValuePair = r.Forces.OrderByDescending((KeyValuePair<Member, double> kv) => kv.Value).FirstOrDefault();
			KeyValuePair<Member, double> keyValuePair2 = r.Forces.OrderBy((KeyValuePair<Member, double> kv) => kv.Value).FirstOrDefault();
			uniformGrid.Children.Add(Getalkaart("Largest tension", (keyValuePair.Value > 1E-09) ? $"{keyValuePair.Value:+0.000} kN" : "-", (keyValuePair.Value > 1E-09) ? ("member " + L(keyValuePair.Key)) : "", Kleuren.Trek));
			uniformGrid.Children.Add(Getalkaart("Largest compression", (keyValuePair2.Value < -1E-09) ? $"{keyValuePair2.Value:0.000} kN" : "-", (keyValuePair2.Value < -1E-09) ? ("member " + L(keyValuePair2.Key) + " (buckling!)") : "", Kleuren.Druk));
			Dictionary<string, Vec3> displacements = r.Displacements;
			string waarde = ((displacements != null && displacements.Count > 0) ? $"{displacements.Values.Max((Vec3 v) => v.Length) * 1000.0:0.00} mm" : "-");
			uniformGrid.Children.Add(Getalkaart("Max. displacement", waarde, "without profiles: A = 1000 mm², steel", Kleuren.Tekst));
		}
		_samenvatting.Children.Add(uniformGrid);
		_samenvatting.Children.Add(Stijl.Zacht($"Solved with the {Tr.Method(r.Method)} in {r.MillisecondsUsed:0.0} ms." + ((_design != null && _as.IncludeSelfWeight && _t.Profiles.Count > 0) ? " Self-weight included." : "")));
		string L(Member m)
		{
			if (!_labels.TryGetValue(m, out string value))
			{
				return m.ToString();
			}
			return value;
		}
	}

	private void VernieuwEisen()
	{
		if (_t.Eisen == null)
		{
			_eisBanner.Background = Stijl.Hover;
			_eisBanner.Child = Stijl.Zacht("This model has no project requirements. Choose KUBO, Octatube or Mammoet on the start screen, or click 'Check again' to pick a project.");
			_eisen.ItemsSource = null;
			return;
		}
		DesignResult design = _design;
		double? voorspeldKg = ((design != null && design.AllProfiles && !double.IsInfinity(design.FailureLoadKg)) ? new double?(design.FailureLoadKg) : ((double?)null));
		DesignResult design2 = _design;
		double? doorzakMm = ((design2 != null && design2.AllProfiles) ? new double?(design2.LoadPointDeflectionMm) : ((double?)null));
		List<RequirementCheck> source = _t.Eisen.Check(_t, voorspeldKg, doorzakMm);
		int num = Enumerable.Count(source, (RequirementCheck x) => !x.Ok && !x.IsWarning);
		int num2 = Enumerable.Count(source, (RequirementCheck x) => !x.Ok && x.IsWarning);
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(new TextBlock
		{
			Text = ((num == 0) ? ("✔  Meets the requirements of " + _t.Eisen.Project) : $"✖  Does not meet {num} requirement{((num == 1) ? "" : "s")} of {_t.Eisen.Project}"),
			FontWeight = FontWeights.SemiBold,
			FontSize = 14.0,
			Foreground = ((num == 0) ? Stijl.Goed : Stijl.Fout)
		});
		if (num2 > 0)
		{
			stackPanel.Children.Add(Stijl.Zacht($"{num2} point{((num2 == 1) ? "" : "s")} of attention (orange)."));
		}
		stackPanel.Children.Add(Stijl.Zacht($"Test load {_t.Eisen.Massa:0.#} kg, max. deflection {_t.Eisen.DoorzakMax:0} mm." + ((!voorspeldKg.HasValue) ? " Load capacity and deflection are checked once every member has a profile (Optimize, F6)." : "")));
		_eisBanner.Child = stackPanel;
		_eisBanner.Background = ((num == 0) ? Stijl.GoedZacht : Stijl.FoutZacht);
		_eisen.ItemsSource = source.Select((RequirementCheck x) =>
		{
			string status = (x.Ok ? "✔" : (x.IsWarning ? "!" : "✖"));
			return new EisRij(status, Tr.Requirement(x.Name), Lang.T(x.Text), x.Ok ? Stijl.Goed : (x.IsWarning ? Stijl.Let : Stijl.Fout));
		}).ToList();
	}

	private void VernieuwInfo()
	{
		Determinacy determinacy = _t.GetDeterminacy();
		List<string> list = new List<string>
		{
			"Model: " + _t.Title,
			$"{((_t.Dim == 2) ? "2D" : "3D")}, {determinacy.Nodes} nodes, {determinacy.Members} members, {determinacy.Reactions} reactions",
			$"m + r - {_t.Dim}n = {determinacy.Members} + {determinacy.Reactions} - {determinacy.Equations} = {determinacy.Degree}: {determinacy.Text}"
		};
		if (_r != null)
		{
			list.Add($"Solved with the {Tr.Method(_r.Method)} in {_r.MillisecondsUsed:0.0} ms (residual {_r.Residual:G3}).");
		}
		List<string> list2 = _t.Validate();
		if (list2.Count > 0)
		{
			list.Add("");
			list.Add("Attention:");
			list.AddRange(list2.Select((string x) => "  - " + x));
		}
		list.Add("");
		list.Add("Analysis settings:");
		list.Add($"  safety factor {_as.SafetyFactor:0.##}, dynamic factor {_as.DynamicFactor:0.##}, self-weight {(_as.IncludeSelfWeight ? "included" : "not included")}, buckling length factor {_as.Beta:0.##}, deflection limit {_as.MaxDeflectionMm:0} mm");
		list.Add($"  bolts {_as.Connections.BoltsPerEnd} × M{_as.Connections.BoltDiameter} (8.8) per member end, end distance {_as.Connections.EndDistance:0} mm");
		list.Add("");
		list.Add("Model limits of this program (be aware):");
		list.Add("  - members are pin-jointed bars (truss analysis); bending from joint eccentricity is included in the member check,");
		list.Add("    not in the global analysis; second-order / non-linear effects are not analysed globally.");
		list.Add("  - material properties of the project sheets are assumed minimum values (DC01 Re = 200, 1050A-H14 Rp0.2 = 85 N/mm²);");
		list.Add("    verify them with a tensile test before the test day.");
		Requirements eisen = _t.Eisen;
		if (eisen != null)
		{
			list.Add("");
			list.Add("Project " + eisen.Project + ": " + eisen.Opdracht);
			list.Add("");
			list.Add("General rules (project booklet):");
			list.AddRange(Requirements.Algemeen.Select((string x) => "  - " + x));
			if (eisen.Aannames.Count > 0)
			{
				list.Add("");
				list.Add("ASSUMPTIONS (check them in the workshop; change them under Requirements > Edit dimensions):");
				list.AddRange(eisen.Aannames.Select((string x) => "  - " + x));
			}
		}
		_info.Text = string.Join(Environment.NewLine, list);
	}

	private void Snapshot()
	{
		_undo.Add(VwpFile.ToJson(_t));
		if (_undo.Count > 100)
		{
			_undo.RemoveAt(0);
		}
		_redo.Clear();
	}

	private void NaWijziging(string melding)
	{
		_r = null;
		_design = null;
		_gewijzigd = true;
		StopAnimatie();
		Vernieuw(melding);
	}

	private void NaProfielWijziging(string melding)
	{
		bool flag = _r != null;
		_gewijzigd = true;
		if (flag)
		{
			Oplossen(stil: true);
		}
		else
		{
			Vernieuw();
		}
		_status.Text = melding;
	}

	private void Herstel(string json, string melding)
	{
		Truss truss = (_t = VwpFile.FromJson(json));
		if (truss.Dim == 2 && _toon3D)
		{
			Wissel3D(aan: false);
		}
		_canvas.Truss = truss;
		_canvas.ClearSelection();
		LeesMateriaal();
		_r = null;
		_design = null;
		_gewijzigd = true;
		if (truss.Dim == 3 && !_toon3D)
		{
			Wissel3D(aan: true);
		}
		Vernieuw(melding);
	}

	private void Ongedaan()
	{
		if (_undo.Count == 0)
		{
			_status.Text = "Nothing to undo";
			return;
		}
		_redo.Add(VwpFile.ToJson(_t));
		List<string> undo = _undo;
		string json = undo[undo.Count - 1];
		_undo.RemoveAt(_undo.Count - 1);
		Herstel(json, "Undone");
	}

	private void Opnieuw()
	{
		if (_redo.Count == 0)
		{
			_status.Text = "Nothing to redo";
			return;
		}
		_undo.Add(VwpFile.ToJson(_t));
		List<string> redo = _redo;
		string json = redo[redo.Count - 1];
		_redo.RemoveAt(_redo.Count - 1);
		Herstel(json, "Redone");
	}

	private static string HintVoor(EditMode m)
	{
		return m switch
		{
			EditMode.Node => "Node: click in the grid  ·  snaps to grid, nodes and dashed alignment guides", 
			EditMode.Member => "Member: click node after node (empty spot = new node)  ·  Shift = 15° steps  ·  Esc = stop", 
			EditMode.Support => "Support: click a node", 
			EditMode.Load => "Load: click a node", 
			EditMode.Delete => "Delete: click a node or member", 
			_ => "Select: click a node or member  ·  drag to move  ·  wheel = zoom, right-drag = pan", 
		};
	}

	private void ZetModus(EditMode m)
	{
		if (_toon3D && m != EditMode.Select)
		{
			if (_t.Dim == 3)
			{
				_status.Text = "In 3D you add nodes and members with Edit > Add node / Add member; drawing with the mouse works in 2D.";
				m = EditMode.Select;
			}
			else
			{
				Wissel3D(aan: false);
			}
		}
		if (m != EditMode.Select && _canvas.ShowDeformed)
		{
			ZetDoorbuiging(aan: false);
		}
		_canvas.Mode = m;
		_canvas.ClearSelection();
		_canvas.Hint = HintVoor(m);
		_canvas.InvalidateVisual();
		foreach (KeyValuePair<EditMode, ToggleButton> item in _modeKnoppen)
		{
			item.Value.IsChecked = item.Key == m;
		}
		_status.Text = HintVoor(m);
	}

	private void Wissel3D(bool aan)
	{
		if (!aan && _t.Dim == 3)
		{
			_status.Text = "A 3D model is only shown in 3D.";
			aan = true;
		}
		_toon3D = aan;
		if (_knop3D != null)
		{
			_knop3D.IsChecked = aan;
		}
		_midden.Content = (aan ? ((FrameworkElement)_view3d.Root) : ((FrameworkElement)_canvas));
		if (aan)
		{
			_view3d.Toon(_t, _r, zoom: true);
		}
		else
		{
			_canvas.InvalidateVisual();
		}
	}

	private void AllesPassend()
	{
		if (_toon3D)
		{
			_view3d.ZoomPassend();
		}
		else
		{
			_canvas.FitView();
		}
	}

	private void Toetsen(object sender, KeyEventArgs e)
	{
		if (_welkom != null && _welkom.Visibility == Visibility.Visible)
		{
			if (e.Key == Key.Escape)
			{
				VerbergWelkom();
				e.Handled = true;
			}
			return;
		}
		bool flag = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
		bool flag2 = Keyboard.FocusedElement is TextBox;
		switch (e.Key)
		{
		case Key.F5:
			Oplossen();
			e.Handled = true;
			break;
		case Key.F3:
			Wissel3D(!_toon3D);
			e.Handled = true;
			break;
		case Key.F6:
			DlgOptimaliseer();
			e.Handled = true;
			break;
		case Key.N:
			if (flag)
			{
				Nieuw(2);
				e.Handled = true;
			}
			break;
		case Key.O:
			if (flag)
			{
				Openen();
				e.Handled = true;
			}
			break;
		case Key.S:
			if (flag)
			{
				Opslaan(als: false);
				e.Handled = true;
			}
			break;
		case Key.Z:
			if (flag && !flag2)
			{
				Ongedaan();
				e.Handled = true;
			}
			break;
		case Key.Y:
			if (flag && !flag2)
			{
				Opnieuw();
				e.Handled = true;
			}
			break;
		case Key.Delete:
			if (!flag2)
			{
				VerwijderSelectie();
				e.Handled = true;
			}
			break;
		case Key.F:
			if (!flag && !flag2)
			{
				AllesPassend();
				e.Handled = true;
			}
			break;
		case Key.A:
			if (!flag && !flag2)
			{
				AutoStaven(minimaal: false);
				e.Handled = true;
			}
			break;
		case Key.M:
			if (!flag && !flag2)
			{
				ZetSymmetrie(!_canvas.Symmetry);
				e.Handled = true;
			}
			break;
		case Key.Escape:
			if (!flag2)
			{
				ZetModus(EditMode.Select);
				e.Handled = true;
			}
			break;
		}
	}

	private bool MagWeggooien()
	{
		if (!_gewijzigd)
		{
			return true;
		}
		return Dlg.Show(this, "The model has unsaved changes. Save first?", "Spantwerk", MessageBoxButton.YesNoCancel, MessageBoxImage.Question) switch
		{
			MessageBoxResult.Cancel => false, 
			MessageBoxResult.Yes => Opslaan(als: false), 
			_ => true, 
		};
	}

	private void Nieuw(int dim)
	{
		if (MagWeggooien())
		{
			ZetModel(new Truss(dim)
			{
				Title = ((dim == 2) ? "New 2D truss" : "New 3D truss")
			}, null, (dim == 2) ? "New 2D truss: choose Node or Member and click in the drawing" : "New 3D truss: add nodes and members with Add node / Add member");
			if (dim == 2)
			{
				ZetModus(EditMode.Node);
			}
		}
	}

	private void NieuwProject(string naam)
	{
		if (MagWeggooien())
		{
			Truss truss = Templates.Project(naam);
			truss.RenameNodes(Naming.LogicalNodeNames(truss));
			ZetModel(truss, null, "Project template " + naam + ": the requirements are shown in the drawing and on the right under Requirements");
			_gewijzigd = true;
			Oplossen();
			_tabs.SelectedItem = _tabEisen;
		}
	}

	private void Openen()
	{
		if (MagWeggooien())
		{
			OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Filter = "Spantwerk / VakwerkFBD project (*.vwp)|*.vwp|JSON (*.json)|*.json|All files|*.*"
			};
			if (openFileDialog.ShowDialog(this) == true)
			{
				OpenFile(openFileDialog.FileName);
			}
		}
	}

	public void OpenFile(string pad)
	{
		try
		{
			Truss truss = VwpFile.Load(pad);
			ZetModel(truss, pad, $"Opened: {Path.GetFileName(pad)} ({truss.NodeCount} nodes, {truss.Members.Count} members)");
			AppSettings.Current.AddRecent(pad);
			VerbergWelkom();
		}
		catch (Exception ex)
		{
			Dlg.Show(this, pad + "\n\n" + ex.Message, "Opening failed", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private bool Opslaan(bool als)
	{
		string text = _pad;
		if (als || text == null)
		{
			SaveFileDialog saveFileDialog = new SaveFileDialog
			{
				Filter = "Spantwerk project (*.vwp)|*.vwp",
				FileName = MaakBestandsnaam(_t.Title) + ".vwp"
			};
			if (saveFileDialog.ShowDialog(this) != true)
			{
				return false;
			}
			text = saveFileDialog.FileName;
		}
		try
		{
			VwpFile.Save(text, _t);
			_pad = text;
			_gewijzigd = false;
			AppSettings.Current.AddRecent(text);
			Vernieuw("Saved: " + text);
			return true;
		}
		catch (Exception ex)
		{
			Dlg.Show(this, ex.Message, "Saving failed", MessageBoxButton.OK, MessageBoxImage.Hand);
			return false;
		}
	}

	private void OpslaanSolidWorks()
	{
		if (_t.Members.Count == 0)
		{
			_status.Text = "There are no members to export yet";
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Export for SolidWorks (STEP)",
			Filter = "STEP file for SolidWorks (*.step)|*.step",
			FileName = MaakBestandsnaam(_t.Title) + ".step"
		};
		if (saveFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		try
		{
			string tekst = StepExport.Schrijf(_t, saveFileDialog.FileName);
			_status.Text = "SolidWorks files saved: " + saveFileDialog.FileName;
			Dlg.Show(this, tekst, "Export for SolidWorks", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		catch (Exception ex)
		{
			Dlg.Show(this, ex.Message, "Export for SolidWorks failed", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private static string MaakBestandsnaam(string titel)
	{
		char[] ongeldig = Path.GetInvalidFileNameChars();
		string text = new string(titel.Select((char c) => (!Enumerable.Contains(ongeldig, c)) ? c : '_').ToArray()).Trim();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return "truss";
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		if (!MagWeggooien())
		{
			e.Cancel = true;
		}
		base.OnClosing(e);
	}

	private void Oplossen()
	{
		Oplossen(stil: false);
	}

	private void Oplossen(bool stil)
	{
		if (_t.NodeCount < 2 || _t.Members.Count == 0)
		{
			_status.Text = "Draw a truss first (at least 2 nodes and 1 member)";
			return;
		}
		try
		{
			_design = DesignCheck.Run(_t, _mat, _as, Naming.MemberLabels(_t));
			_r = _design.Result;
		}
		catch (InvalidOperationException ex)
		{
			_r = null;
			_design = null;
			Vernieuw("Solving failed: see the message");
			if (!stil)
			{
				Dlg.Show(this, ex.Message + "\n\nTip: use Auto members to add the missing members.", "Solve", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
			return;
		}
		Vernieuw($"Solved with the {Tr.Method(_r.Method)} in {_r.MillisecondsUsed:0.0} ms" + (_design.AllProfiles ? $"  ·  mass {Gram(_design.TotalMass)}  ·  failure load {_design.FailureLoadKg:0} kg  ·  efficiency {_design.Efficiency:0}×" : ""));
		if (!stil && _tabs.SelectedItem == _tabInfo)
		{
			_tabs.SelectedItem = _tabResultaten;
		}
	}

	private void EisenToetsen()
	{
		if (_t.Eisen == null)
		{
			Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Project requirements", new Veld[1]
			{
				new Veld("p", "Project", "KUBO", Requirements.ProjectNames.ToArray())
			}, "This model has no project requirements yet. Which project do you want to check it against?");
			if (dictionary == null)
			{
				return;
			}
			Snapshot();
			_t.Eisen = Requirements.Default(dictionary["p"]);
			_gewijzigd = true;
		}
		Vernieuw();
		_tabs.SelectedItem = _tabEisen;
		bool flag = (from x in _t.Eisen.Check(_t)
			where !x.IsWarning
			select x).All((RequirementCheck x) => x.Ok);
		_status.Text = (flag ? "The model meets the project requirements" : "The model does NOT meet all project requirements (see Requirements)");
	}

	private void DlgEisenAanpassen()
	{
		if (_t.Eisen == null)
		{
			EisenToetsen();
			if (_t.Eisen == null)
			{
				return;
			}
		}
		Requirements e = _t.Eisen.Clone();
		List<Veld> velden = new List<Veld>();
		Dictionary<string, Action<double>> zetters = new Dictionary<string, Action<double>>();
		velden.Add(new Veld("massa", "Test load [kg]", InvoerVenster.Tekst(e.Massa)));
		zetters["massa"] = (double v) =>
		{
			e.Massa = v;
		};
		velden.Add(new Veld("doorzak", "Max. deflection [mm]", InvoerVenster.Tekst(e.DoorzakMax)));
		zetters["doorzak"] = (double v) =>
		{
			e.DoorzakMax = v;
		};
		M("bx0", "Build space left [mm]", e.Bouwruimte.X0, (double v) =>
		{
			e.Bouwruimte.X0 = v;
		});
		M("bx1", "Build space right [mm]", e.Bouwruimte.X1, (double v) =>
		{
			e.Bouwruimte.X1 = v;
		});
		M("bh", "Maximum height [mm]", e.Bouwruimte.YMax, (double v) =>
		{
			e.Bouwruimte.YMax = v;
		});
		for (int num = 0; num < e.VrijeRuimtes.Count; num++)
		{
			FreeSpace r = e.VrijeRuimtes[num];
			M($"v{num}x0", r.Naam + ": left [mm]", r.X0, (double v) =>
			{
				r.X0 = v;
			});
			M($"v{num}x1", r.Naam + ": right [mm]", r.X1, (double v) =>
			{
				r.X1 = v;
			});
			M($"v{num}y0", r.Naam + ": bottom [mm]", r.Y0, (double v) =>
			{
				r.Y0 = v;
			});
			M($"v{num}y1", r.Naam + ": top [mm]", r.Y1, (double v) =>
			{
				r.Y1 = v;
			});
		}
		for (int num2 = 0; num2 < e.Cirkels.Count; num2++)
		{
			CircleSpace c = e.Cirkels[num2];
			M($"c{num2}x", c.Naam + ": centre x [mm]", c.X, (double v) =>
			{
				c.X = v;
			});
			M($"c{num2}y", c.Naam + ": centre height [mm]", c.Y, (double v) =>
			{
				c.Y = v;
			});
			M($"c{num2}d", c.Naam + ": diameter [mm]", c.D, (double v) =>
			{
				c.D = v;
			});
		}
		for (int num3 = 0; num3 < e.Grondplaten.Count; num3++)
		{
			BasePlate g = e.Grondplaten[num3];
			M($"g{num3}x0", g.Naam + ": from [mm]", g.X0, (double v) =>
			{
				g.X0 = v;
			});
			M($"g{num3}x1", g.Naam + ": to [mm]", g.X1, (double v) =>
			{
				g.X1 = v;
			});
		}
		M("lx", "Load point: x [mm]", e.Lastpunt.X, (double v) =>
		{
			e.Lastpunt.X = v;
		});
		M("ldx", "Load point: tolerance x [mm]", e.Lastpunt.Dx, (double v) =>
		{
			e.Lastpunt.Dx = v;
		});
		M("ly", "Load point: minimum height [mm]", e.Lastpunt.YMin, (double v) =>
		{
			e.Lastpunt.YMin = v;
		});
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Project requirements " + e.Project, velden, "Dimensions in mm, from the left edge and the top of the pallet. " + string.Join(" ", e.Aannames));
		if (dictionary == null)
		{
			return;
		}
		try
		{
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				zetters[item.Key](InvoerVenster.Getal(item.Value));
			}
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter a number everywhere.", "Project requirements", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		Snapshot();
		_t.Eisen = e;
		NaWijziging("Project requirements changed");
		EisenToetsen();
		void M(string key, string label, double waardeM, Action<double> zet)
		{
			velden.Add(new Veld(key, label, InvoerVenster.Tekst(Math.Round(waardeM * 1000.0, 1))));
			zetters[key] = (double v) =>
			{
				zet(v / 1000.0);
			};
		}
	}

	private void Modelcontrole()
	{
		Determinacy determinacy = _t.GetDeterminacy();
		List<string> list = _t.Validate();
		Dlg.Show(this, $"{determinacy.Text} (m + r - {_t.Dim}n = {determinacy.Degree}).\n\n" + ((list.Count == 0) ? "No warnings." : string.Join("\n", list)), "Model check", MessageBoxButton.OK, MessageBoxImage.Asterisk);
	}

	private void DlgNaar3D()
	{
		if (_t.Dim != 2 || _t.Members.Count == 0)
		{
			Dlg.Show(this, "Draw or open a 2D truss first. This function turns it into a 3D model.", "2D to 3D", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		if (_t.SupportsByNode.Count < 2)
		{
			Dlg.Show(this, "The truss needs at least two supports.", "2D to 3D", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		bool flag = _t.Eisen != null || _t.ModelSize() < 3.0;
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "2D to 3D (parallel trusses)", new Veld[3]
		{
			new Veld("n", "Number of trusses", flag ? "2" : "3"),
			new Veld("d", "Distance between the trusses [m] (one value, or per bay separated by ;)", flag ? "0.25" : "4"),
			new Veld("v", "Purlins and bracing", "automatic (stable)", new string[2] { "automatic (stable)", "none (draw yourself)" })
		}, flag ? "The truss is repeated a few times one behind the other (y = depth). For the project 0.25 m is a good choice: the bolt square of the base plate." : "The truss is repeated one behind the other (y = length of the roof). Purlins and the minimal bracing make the whole stable.");
		if (dictionary == null)
		{
			return;
		}
		try
		{
			int aantal = (int)InvoerVenster.Getal(dictionary["n"]);
			List<double> stappen = Spanten3D.ParseStappen(dictionary["d"], aantal);
			(Truss model, Spanten3DInfo info) tuple = Spanten3D.Maak(_t, aantal, stappen, dictionary["v"].StartsWith("auto"));
			Truss item = tuple.model;
			Spanten3DInfo item2 = tuple.info;
			string item3 = VwpFile.ToJson(_t);
			List<string> collection = _undo.ToList();
			ZetModel(item, null, item2.Tekst);
			_undo.AddRange(collection);
			_undo.Add(item3);
			_gewijzigd = true;
			if (item2.Stabiel)
			{
				Oplossen();
			}
			Dlg.Show(this, item2.Tekst + "\n\nRotate with the left mouse button, zoom with the wheel. Back to 2D: Ctrl+Z.", "2D to 3D", MessageBoxButton.OK, item2.Stabiel ? MessageBoxImage.Asterisk : MessageBoxImage.Exclamation);
		}
		catch (Exception ex) when (ex is ArgumentException || ex is FormatException)
		{
			Dlg.Show(this, ex.Message, "2D to 3D", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private static Brush BenutKleur(double u)
	{
		if (!(u > 1.0))
		{
			if (!(u > 0.85))
			{
				return Stijl.Goed;
			}
			return Stijl.Let;
		}
		return Stijl.Fout;
	}

	private void DlgInstellingen()
	{
		ConnectionSettings connections = _as.Connections;
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Loads & safety", new Veld[11]
		{
			new Veld("sf", "Safety factor (forces × SF must be below the capacity)", InvoerVenster.Tekst(_as.SafetyFactor)),
			new Veld("dyn", "Dynamic load factor (1.0 = static)", InvoerVenster.Tekst(_as.DynamicFactor)),
			new Veld("eg", "Include self-weight (members and joints)", _as.IncludeSelfWeight ? "yes" : "no", Veld.JaNee),
			new Veld("beta", "Buckling length factor β (1.0 = pinned ends)", InvoerVenster.Tekst(_as.Beta)),
			new Veld("dz", "Deflection limit at the load [mm]", InvoerVenster.Tekst(_as.MaxDeflectionMm)),
			new Veld("cc", "Check bolts (shear and bearing)", _as.CheckConnections ? "yes" : "no", Veld.JaNee),
			new Veld("bd", "Bolt size", $"M{connections.BoltDiameter}", new string[5] { "M3", "M4", "M5", "M6", "M8" }),
			new Veld("bn", "Bolts per member end", connections.BoltsPerEnd.ToString(CultureInfo.InvariantCulture)),
			new Veld("e1", "End distance e1 [mm]", InvoerVenster.Tekst(connections.EndDistance)),
			new Veld("gm", "Count bolts and gusset plates in the mass", connections.IncludeMass ? "yes" : "no", Veld.JaNee),
			new Veld("ga", "Gusset area per member end [mm²]", InvoerVenster.Tekst(connections.GussetAreaPerEnd))
		}, "These settings are used by Solve, the optimizer and the simulation lab. The predicted failure load is calculated without safety factor; the working load = failure load / safety factor.");
		if (dictionary != null)
		{
			try
			{
				_as.SafetyFactor = Math.Max(1.0, InvoerVenster.Getal(dictionary["sf"]));
				_as.DynamicFactor = Math.Max(1.0, InvoerVenster.Getal(dictionary["dyn"]));
				_as.IncludeSelfWeight = dictionary["eg"] == "yes";
				_as.Beta = Math.Max(0.3, InvoerVenster.Getal(dictionary["beta"]));
				_as.MaxDeflectionMm = InvoerVenster.Getal(dictionary["dz"]);
				_as.CheckConnections = dictionary["cc"] == "yes";
				string text = dictionary["bd"];
				connections.BoltDiameter = int.Parse(text.Substring(1, text.Length - 1), CultureInfo.InvariantCulture);
				connections.BoltsPerEnd = Math.Max(1, (int)InvoerVenster.Getal(dictionary["bn"]));
				connections.EndDistance = InvoerVenster.Getal(dictionary["e1"]);
				connections.IncludeMass = dictionary["gm"] == "yes";
				connections.GussetAreaPerEnd = InvoerVenster.Getal(dictionary["ga"]);
			}
			catch (FormatException)
			{
				Dlg.Show(this, "Enter valid numbers.", "Loads & safety", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			if (_r != null)
			{
				Oplossen(stil: true);
			}
			else
			{
				Vernieuw();
			}
			_status.Text = $"Safety factor {_as.SafetyFactor:0.##}, dynamic × {_as.DynamicFactor:0.##}, self-weight {(_as.IncludeSelfWeight ? "on" : "off")}";
		}
	}

	private void DlgPlaten()
	{
		SheetSettings sheets = _os.Sheets;
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Available sheets", new Veld[9]
		{
			new Veld("sl", "Steel sheet length [mm]", InvoerVenster.Tekst(sheets.SteelLength)),
			new Veld("sw", "Steel sheet width [mm]", InvoerVenster.Tekst(sheets.SteelWidth)),
			new Veld("sn", "Number of steel sheets", sheets.SteelSheets.ToString()),
			new Veld("al", "Aluminium sheet length [mm]", InvoerVenster.Tekst(sheets.AluLength)),
			new Veld("aw", "Aluminium sheet width [mm]", InvoerVenster.Tekst(sheets.AluWidth)),
			new Veld("an", "Number of aluminium sheets", sheets.AluSheets.ToString()),
			new Veld("t", "Sheet thickness [mm]", InvoerVenster.Tekst(_os.Thickness)),
			new Veld("k", "Cutting loss between strips [mm]", InvoerVenster.Tekst(sheets.Kerf)),
			new Veld("ms", "Longest strip the shear can cut [mm]", InvoerVenster.Tekst(sheets.MaxStrip))
		}, "Project: one sheet of steel and one sheet of aluminium, 1000 × 500 × 2 mm. The optimizer keeps the design within these sheets.");
		if (dictionary == null)
		{
			return;
		}
		try
		{
			sheets.SteelLength = InvoerVenster.Getal(dictionary["sl"]);
			sheets.SteelWidth = InvoerVenster.Getal(dictionary["sw"]);
			sheets.SteelSheets = (int)InvoerVenster.Getal(dictionary["sn"]);
			sheets.AluLength = InvoerVenster.Getal(dictionary["al"]);
			sheets.AluWidth = InvoerVenster.Getal(dictionary["aw"]);
			sheets.AluSheets = (int)InvoerVenster.Getal(dictionary["an"]);
			_os.Thickness = InvoerVenster.Getal(dictionary["t"]);
			sheets.Kerf = InvoerVenster.Getal(dictionary["k"]);
			sheets.MaxStrip = InvoerVenster.Getal(dictionary["ms"]);
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid numbers.", "Sheets", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private async void DlgOptimaliseer()
	{
		if (_t.Members.Count == 0)
		{
			_status.Text = "Draw a truss first";
			return;
		}
		if (_t.Loads.Count == 0)
		{
			Dlg.Show(this, "Put a load on the truss first (Load, or Analysis > Test load).", "Optimize", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		List<Veld> list = new List<Veld>
		{
			new Veld("st", "Steel (DC01 sheet)", _os.UseSteel ? "yes" : "no", Veld.JaNee),
			new Veld("al", "Aluminium (1050A sheet)", _os.UseAluminium ? "yes" : "no", Veld.JaNee)
		};
		string[] vormen = Vormen;
		foreach (string text in vormen)
		{
			list.Add(new Veld("v_" + text, Tr.ShapeLong(text), _os.Shapes.Contains(text) ? "yes" : "no", Veld.JaNee));
		}
		list.Add(new Veld("t", "Sheet thickness [mm]", InvoerVenster.Tekst(_os.Thickness)));
		list.Add(new Veld("min", "Smallest profile size [mm]", InvoerVenster.Tekst(_os.MinSize)));
		list.Add(new Veld("max", "Largest profile size [mm]", InvoerVenster.Tekst(_os.MaxSize)));
		list.Add(new Veld("stap", "Size step [mm]", InvoerVenster.Tekst(_os.Step)));
		list.Add(new Veld("umax", "Maximum utilisation (1.0 = 100 %)", InvoerVenster.Tekst(_os.MaxUtil)));
		list.Add(new Veld("pl", "Stay within the available sheets", _os.RespectSheets ? "yes" : "no", Veld.JaNee));
		Dictionary<string, string> r = InvoerVenster.Vraag(this, "Optimize: lightest profile per member", list, $"Every member gets the lightest profile that carries its force × safety factor {_as.SafetyFactor:0.##} (yielding, net section, buckling, " + "torsional buckling, local buckling, joint eccentricity, bolts). Steel and aluminium are compared per member, the analysis is repeated with the new stiffness and self-weight until nothing changes, and members move to the other metal if a sheet is full.");
		if (r == null)
		{
			return;
		}
		try
		{
			_os.UseSteel = r["st"] == "yes";
			_os.UseAluminium = r["al"] == "yes";
			_os.Shapes = new HashSet<string>(Vormen.Where((string v) => r["v_" + v] == "yes"));
			_os.Thickness = InvoerVenster.Getal(r["t"]);
			_os.MinSize = InvoerVenster.Getal(r["min"]);
			_os.MaxSize = InvoerVenster.Getal(r["max"]);
			_os.Step = Math.Max(1.0, InvoerVenster.Getal(r["stap"]));
			_os.MaxUtil = InvoerVenster.Getal(r["umax"]);
			_os.RespectSheets = r["pl"] == "yes";
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid numbers.", "Optimize", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if ((!_os.UseSteel && !_os.UseAluminium) || _os.Shapes.Count == 0)
		{
			Dlg.Show(this, "Allow at least one metal and one shape.", "Optimize", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		Truss model = _t.Clone();
		AnalysisSettings a = _as.Clone();
		OptimizerSettings o = _os.Clone();
		Materiaal mat = _mat;
		Cursor = Cursors.Wait;
		_status.Text = "Optimizing ...";
		Progress<string> voortgang = new Progress<string>((string s) =>
		{
			_status.Text = "Optimizing: " + s;
		});
		OptimizerResult optimizerResult;
		try
		{
			optimizerResult = await Task.Run(() => Optimizer.Run(model, mat, a, o, default, voortgang));
		}
		catch (InvalidOperationException ex2)
		{
			Cursor = null;
			Dlg.Show(this, ex2.Message + "\n\nTip: use Auto members to make the truss stable.", "Optimize", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		Cursor = null;
		Snapshot();
		_t.Profiles.Clear();
		foreach (KeyValuePair<Member, string> profile in optimizerResult.Model.Profiles)
		{
			_t.Profiles[profile.Key] = profile.Value;
		}
		_gewijzigd = true;
		Oplossen(stil: true);
		_tabs.SelectedItem = _tabProfielen;
		if (_canvas.ColorBy == ColorMode.Plain)
		{
			ZetKleur("Utilisation");
		}
		DesignResult design = _design;
		List<string> list2 = new List<string>();
		if (design != null)
		{
			list2.Add($"Total mass {Gram(design.TotalMass)} (members {Gram(design.MemberMass)}, joints {Gram(design.ConnectionMass)}).");
			list2.Add($"Predicted failure load {design.FailureLoadKg:0} kg  →  efficiency {design.Efficiency:0}× own weight.");
			list2.Add($"Highest utilisation {design.MaxUtil * 100.0:0} % (safety factor {_as.SafetyFactor:0.##}); deflection at the load {design.LoadPointDeflectionMm:0.00} mm.");
			int value = Enumerable.Count(design.Members, (MemberEval m) =>
			{
				Materiaal material = m.Material;
				return material != null && !material.IsAlu;
			});
			int value2 = Enumerable.Count(design.Members, (MemberEval m) => m.Material?.IsAlu ?? false);
			list2.Add($"{value} steel and {value2} aluminium members; {optimizerResult.Candidates} candidate profiles compared, {optimizerResult.Iterations} analysis iterations.");
		}
		NestingResult nesting = optimizerResult.Nesting;
		if (nesting != null)
		{
			list2.Add(nesting.Fits ? $"Fits on the sheets: steel {nesting.Area(alu: false) / 10000.0:0} cm², aluminium {nesting.Area(alu: true) / 10000.0:0} cm²." : $"Does NOT fit on the available sheets ({Enumerable.Count(nesting.Sheets, (SheetLayout s) => s.Extra)} extra sheet(s) needed). See the cutting plan.");
		}
		list2.AddRange(optimizerResult.Log);
		_status.Text = ((design == null) ? "Optimized" : $"Optimized: {Gram(design.TotalMass)}, failure load {design.FailureLoadKg:0} kg, efficiency {design.Efficiency:0}×");
		MainWindow owner = this;
		string tekst = string.Join("\n\n", list2);
		int icoon;
		if (optimizerResult.NoSolution.Count <= 0)
		{
			NestingResult? nesting2 = optimizerResult.Nesting;
			if (nesting2 == null || nesting2.Fits)
			{
				icoon = 64;
				goto IL_0a28;
			}
		}
		icoon = 48;
		goto IL_0a28;
		IL_0a28:
		Dlg.Show(owner, tekst, "Optimize: result", MessageBoxButton.OK, (MessageBoxImage)icoon);
	}

	private void DlgProfielToewijzen(Member? alleen)
	{
		if (_t.Members.Count == 0)
		{
			return;
		}
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Same profile for all members", new Veld[5]
		{
			new Veld("v", "Shape", Tr.ShapeLong("koker"), Vormen.Select(Tr.ShapeLong).ToArray()),
			new Veld("m", "Metal", "Steel (DC01)", new string[2] { "Steel (DC01)", "Aluminium (1050A)" }),
			new Veld("h", "h / width [mm]", "20"),
			new Veld("b", "flange b [mm] (U, box, 2U)", "20"),
			new Veld("t", "t [mm]", InvoerVenster.Tekst(_os.Thickness))
		}, "Useful to compare one uniform profile with the optimized design. A single member is changed in the properties panel (click the member).");
		if (dictionary == null)
		{
			return;
		}
		try
		{
			string text = Vormen[Array.IndexOf(Vormen.Select(Tr.ShapeLong).ToArray(), dictionary["v"])];
			double num = InvoerVenster.Getal(dictionary["h"]);
			double num2 = InvoerVenster.Getal(dictionary["b"]);
			double num3 = InvoerVenster.Getal(dictionary["t"]);
			if (num <= 2.0 * num3 || num3 <= 0.0)
			{
				throw new FormatException();
			}
			string vorm = text;
			double h = num;
			bool flag;
			switch (text)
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
			Profiel profiel = Profielen.Maak(vorm, h, flag ? num : num2, num3, dictionary["m"].StartsWith("Alu") ? Optimizer.Aluminium : Optimizer.Steel);
			Snapshot();
			object obj;
			if (alleen.HasValue)
			{
				Member valueOrDefault = alleen.GetValueOrDefault();
				obj = new Member[1] { valueOrDefault };
			}
			else
			{
				obj = _t.Members.ToArray();
			}
			Member[] array = (Member[])obj;
			foreach (Member key in array)
			{
				_t.Profiles[key] = profiel.Naam;
			}
			NaProfielWijziging("Profile " + Tr.Profile(profiel.Naam) + " for " + ((!alleen.HasValue) ? "all members" : "the member"));
			if (_r == null)
			{
				Oplossen(stil: true);
			}
			_tabs.SelectedItem = _tabProfielen;
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid sizes: h larger than 2 × t.", "Profile", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void DlgMateriaal()
	{
		if (_t.Members.Count == 0)
		{
			_status.Text = "Draw a truss first";
			return;
		}
		if (_r == null)
		{
			Oplossen();
			if (_r == null)
			{
				return;
			}
		}
		string[] keuzes = Materialen.Alle.Select(Tr.Material).ToArray();
		Dictionary<string, string> r = InvoerVenster.Vraag(this, "Standard sections", new Veld[3]
		{
			new Veld("mat", "Material", Tr.Material(_mat), keuzes),
			new Veld("fam", "Section types", _mat.Project ? SoortenPlaat[0] : SoortenStaal[0], SoortenStaal.Concat(SoortenPlaat).ToArray()),
			new Veld("ext", "Wall thicknesses", "standard series", new string[2] { "standard series", "extended (all EN 10219 wall thicknesses)" })
		}, "Chooses per member the lightest section from the fixed list (like F6 in VakwerkFBD 3.3). For the project, Optimize (lightest) is better: it uses any size, both metals and also strips, 2L and 2U.");
		if (r != null)
		{
			Materiaal mat = Materialen.Alle.First((Materiaal m) => Tr.Material(m) == r["mat"]);
			string text = r["fam"];
			string[] array;
			if (text == SoortenStaal[1])
			{
				array = new string[1] { "CHS (ronde buis)" };
			}
			else if (text == SoortenStaal[2])
			{
				array = new string[1] { "SHS (vierkante koker)" };
			}
			else if (text == SoortenStaal[3])
			{
				array = new string[1] { "RHS (rechth. koker)" };
			}
			else if (text == SoortenPlaat[1])
			{
				array = Profielen.FamiliesAlle;
			}
			else
			{
				array = ((!(text == SoortenPlaat[0])) ? Profielen.Families : Profielen.FamiliesGesloten);
			}
			string[] families = array;
			Snapshot();
			_t.Profiles.Clear();
			Dictionary<Member, double> krachten = _r.Forces.ToDictionary((KeyValuePair<Member, double> kv) => kv.Key, (KeyValuePair<Member, double> kv) => kv.Value * _as.SafetyFactor);
			Advies advies = MateriaalAdvies.Bereken(_t, krachten, mat, families, _as.Beta, 1.0, r["ext"].StartsWith("extended"));
			_mat = mat;
			Truss t = _t;
			if (t.Extra == null)
			{
				JsonObject jsonObject = (t.Extra = new JsonObject());
			}
			_t.Extra["materiaal"] = _mat.Naam;
			_gewijzigd = true;
			Oplossen(stil: true);
			_tabs.SelectedItem = _tabProfielen;
			_status.Text = "Standard sections chosen: " + Tr.Material(_mat) + ((advies.Ontbreekt.Count > 0) ? $"  -  {advies.Ontbreekt.Count} members without a suitable section!" : "");
		}
	}

	private void LeesMateriaal()
	{
		JsonNode jsonNode = _t.Extra?["materiaal"];
		if (jsonNode != null && Materialen.TryGet(jsonNode.GetValue<string>(), out Materiaal m))
		{
			_mat = m;
		}
		else
		{
			_mat = Materialen.Get("Staal DC01 (project)");
		}
	}

	private void ProfielenWissen()
	{
		if (_t.Profiles.Count == 0)
		{
			_status.Text = "No profiles chosen";
			return;
		}
		Snapshot();
		_t.Profiles.Clear();
		NaProfielWijziging("Profiles cleared");
	}

	private void VernieuwProfielen()
	{
		_profielSamenvatting.Children.Clear();
		if (_t.Profiles.Count == 0)
		{
			_profielen.ItemsSource = null;
			_profielSamenvatting.Children.Add(Stijl.Kaart(Stijl.Zacht("No profiles yet. Press Optimize (F6): every member gets the lightest profile (steel or aluminium; strip, L, U, box, 2L or 2U) that carries its force with the safety factor. Or click a member and assign a profile yourself.")));
			return;
		}
		if (_design == null)
		{
			_profielen.ItemsSource = _t.Members.Select((Member m) => new ProfielRij(_labels.TryGetValue(m, out string value) ? value : m.ToString(), _t.Profiles.TryGetValue(m, out string value2) ? Tr.Profile(value2) : "-", "", "", "", "", "solve first (F5)", "", Stijl.TekstZacht)).ToList();
			_profielSamenvatting.Children.Add(Stijl.Kaart(Stijl.Zacht("Profiles chosen; solve the model (F5) to see the utilisation.")));
			return;
		}
		DesignResult design = _design;
		_profielen.ItemsSource = (from x in design.Members.OrderBy((MemberEval x) => x.Label, StringComparer.Ordinal)
			select x.HasProfile ? new ProfielRij(x.Label, Tr.ProfileShort(x.Profile), Tr.MaterialShort(x.Material), G(x.N, "+0.000;-0.000;0"), G(x.L * 1000.0, "0"), G(x.Util * 100.0, "0") + " %", Tr.Governing(x.Governing) + (x.SlenderOk ? "" : "  (too slender)"), G(x.Mass * 1000.0, "0.0"), x.Ok ? BenutKleur(x.Util) : Stijl.Fout) : new ProfielRij(x.Label, "-", "", G(x.N, "+0.000;-0.000;0"), "-", "no profile", "", "", Stijl.Fout)).ToList();
		int num = Enumerable.Count(design.Members, (MemberEval x) => !x.Ok);
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3
		};
		uniformGrid.Children.Add(Getalkaart("Structure mass", Gram(design.TotalMass), $"{Enumerable.Count(design.Members, (MemberEval m) =>
		{
			Materiaal material = m.Material;
			return material != null && !material.IsAlu;
		})} steel, {Enumerable.Count(design.Members, (MemberEval m) => m.Material?.IsAlu ?? false)} alu members", Kleuren.Tekst));
		uniformGrid.Children.Add(Getalkaart("Highest utilisation", $"{design.MaxUtil * 100.0:0} %", (num == 0) ? "all members OK" : $"{num} member(s) not OK", BenutKleur(design.MaxUtil)));
		uniformGrid.Children.Add(Getalkaart("Efficiency", double.IsInfinity(design.FailureLoadKg) ? "-" : $"{design.Efficiency:0}×", double.IsInfinity(design.FailureLoadKg) ? "" : $"fails at {design.FailureLoadKg:0} kg", Stijl.Accent));
		_profielSamenvatting.Children.Add(uniformGrid);
		_profielSamenvatting.Children.Add(Stijl.Zacht($"Green < 85 %, orange 85-100 %, red > 100 % (forces × SF {_as.SafetyFactor:0.##}). Click a row to select the member."));
		static string G(double v, string f)
		{
			return v.ToString(f, CultureInfo.InvariantCulture);
		}
	}

	private void ToonSnijplan()
	{
		if (!_t.Profiles.Values.Any((string p) => Profielen.Zoek(p)?.Project ?? false))
		{
			Dlg.Show(this, "There are no sheet profiles yet. Press Optimize (F6) or assign profiles first.", "Cutting plan", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		NestingResult n = Nesting.Nest(Nesting.Pieces(_t, _mat, _labels, _os.Sheets), _os.Sheets);
		new NestingWindow(this, n, _os.Sheets, _t.Title).Show();
	}

	private void ZetDoorbuiging(bool aan)
	{
		if (aan && _r?.Displacements == null)
		{
			Oplossen(stil: true);
		}
		if (aan && _r?.Displacements == null)
		{
			_knopDoorbuig.IsChecked = false;
			return;
		}
		if (aan && _canvas.Mode != EditMode.Select)
		{
			ZetModus(EditMode.Select);
		}
		TrussCanvas2D canvas = _canvas;
		bool showDeformed = (_view3d.ShowDeformed = aan);
		canvas.ShowDeformed = showDeformed;
		if (_knopDoorbuig != null)
		{
			_knopDoorbuig.IsChecked = aan;
		}
		if (!aan)
		{
			StopAnimatie();
		}
		TrussCanvas2D canvas2 = _canvas;
		double deformPhase = (_view3d.DeformPhase = 1.0);
		canvas2.DeformPhase = deformPhase;
		_canvas.InvalidateVisual();
		if (_toon3D)
		{
			_view3d.Toon(_t, _r);
		}
		if (aan && _design != null)
		{
			_status.Text = $"Deflection at the load: {_design.LoadPointDeflectionMm:0.00} mm (limit {_as.MaxDeflectionMm:0} mm), largest {_design.MaxDeflectionMm:0.00} mm at {_design.MaxDeflectionNode}";
		}
	}

	private void ZetSchaal(string s)
	{
		double num = (s.StartsWith("Auto") ? 0.0 : double.Parse(s.Split('×')[0], CultureInfo.InvariantCulture));
		TrussCanvas2D canvas = _canvas;
		double deformScale = (_view3d.DeformScale = num);
		canvas.DeformScale = deformScale;
		_canvas.InvalidateVisual();
		if (_toon3D)
		{
			_view3d.Toon(_t, _r);
		}
	}

	private void StartAnimatie()
	{
		if (!_canvas.ShowDeformed)
		{
			ZetDoorbuiging(aan: true);
		}
		if (!_canvas.ShowDeformed)
		{
			_knopAnim.IsChecked = false;
			return;
		}
		_animStart = DateTime.Now;
		_anim.Start();
		_knopAnim.IsChecked = true;
	}

	private void StopAnimatie()
	{
		if (_anim.IsEnabled)
		{
			_anim.Stop();
			if (_knopAnim != null)
			{
				_knopAnim.IsChecked = false;
			}
			TrussCanvas2D canvas = _canvas;
			double deformPhase = (_view3d.DeformPhase = 1.0);
			canvas.DeformPhase = deformPhase;
			_canvas.InvalidateVisual();
			if (_toon3D)
			{
				_view3d.Toon(_t, _r);
			}
		}
	}

	private void AnimatieStap()
	{
		double totalSeconds = (DateTime.Now - _animStart).TotalSeconds;
		double num = (1.0 - Math.Cos(totalSeconds * Math.PI / 1.2)) / 2.0;
		TrussCanvas2D canvas = _canvas;
		double deformPhase = (_view3d.DeformPhase = num);
		canvas.DeformPhase = deformPhase;
		if (_toon3D)
		{
			_view3d.Toon(_t, _r);
		}
		else
		{
			_canvas.InvalidateVisual();
		}
	}

	private void ToonWelkom()
	{
		if (_welkom == null)
		{
			_welkom = new WelcomeScreen();
			_welkom.NewModel += (int d) =>
			{
				Nieuw(d);
				VerbergWelkom();
			};
			_welkom.Template += (string n) =>
			{
				NieuwProject(n);
				VerbergWelkom();
			};
			_welkom.Generator += (string? t) =>
			{
				DlgGenerator(t);
			};
			_welkom.OpenFile += () =>
			{
				Openen();
			};
			_welkom.OpenRecent += OpenFile;
			_welkom.SimulationLab += (string? p) =>
			{
				OpenSimLab(p);
			};
			_welkom.Close += VerbergWelkom;
			_root.Children.Add(_welkom);
		}
		_welkom.Refresh();
		_welkom.Visibility = Visibility.Visible;
	}

	private void VerbergWelkom()
	{
		if (_welkom != null && _welkom.Visibility == Visibility.Visible)
		{
			_welkom.Visibility = Visibility.Collapsed;
			ToonUitlegAlsNodig();
		}
	}

	private void ToonUitlegAlsNodig()
	{
		if (!_uitlegGetoond && AppSettings.Current.ShowHowItWorks)
		{
			_uitlegGetoond = true;
			Dispatcher.BeginInvoke((Action)(() =>
			{
				ToonUitleg(gevraagd: false);
			}), DispatcherPriority.ApplicationIdle);
		}
	}

	private void ToonUitleg(bool gevraagd)
	{
		_uitlegGetoond = true;
		new HowItWorksDialog(this).ShowDialog();
	}

	private void OpenSimLab(string? project)
	{
		SimulationLab simulationLab = new SimulationLab(this, project, (_t.Dim == 2 && _t.Members.Count > 0) ? _t.Clone() : null, _as, _os);
		simulationLab.OpenInEditor += (Truss t) =>
		{
			if (MagWeggooien())
			{
				ZetModel(t, null, "From the simulation lab: " + t.Title);
				_gewijzigd = true;
				VerbergWelkom();
				Oplossen(stil: true);
				_tabs.SelectedItem = _tabProfielen;
				Activate();
			}
		};
		simulationLab.Show();
	}

	private List<StukRegel> StukRegels()
	{
		List<StukRegel> list = new List<StukRegel>();
		foreach (IGrouping<string, Member> item in from key in _t.Members
			group key by (!_t.Profiles.TryGetValue(key, out string value)) ? "(no profile)" : value into g
			orderby g.Key
			select g)
		{
			double num = item.Sum((Member m2) => _t.Length(m2));
			Profiel profiel = Profielen.Zoek(item.Key);
			Materiaal m = DesignCheck.MaterialOf(profiel, _mat);
			list.Add(new StukRegel((profiel == null) ? item.Key : Tr.Profile(profiel.Naam), (profiel == null) ? "-" : Tr.Material(m), item.Count(), num, (profiel == null) ? 0.0 : (profiel.MassaPerM(m) * num)));
		}
		return list;
	}

	private void Stuklijst()
	{
		if (_t.Members.Count == 0)
		{
			_status.Text = "There are no members yet";
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Save bill of materials",
			Filter = "CSV for Excel (*.csv)|*.csv",
			FileName = MaakBestandsnaam(_t.Title) + " bill of materials.csv"
		};
		if (saveFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		StringBuilder stringBuilder = new StringBuilder("sep=;\r\nProfile;Material;Number of members;Total length [m];Mass [kg]\r\n");
		foreach (StukRegel item in StukRegels())
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 5, stringBuilder2);
			handler.AppendFormatted(item.Profiel);
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Materiaal);
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Aantal);
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Lengte.ToString("0.000", invariantCulture));
			handler.AppendLiteral(";");
			handler.AppendFormatted(item.Massa.ToString("0.000", invariantCulture));
			handler.AppendLiteral("\r\n");
			stringBuilder3.Append(ref handler);
		}
		stringBuilder.Append("\r\nMember;Nodes;Profile;Length [mm];N [kN];Utilisation [%]\r\n");
		foreach (Member m in _t.Members)
		{
			MemberEval memberEval = _design?.Members.FirstOrDefault((MemberEval x) => x.Member == m);
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 7, stringBuilder2);
			handler.AppendFormatted(_labels.TryGetValue(m, out string value) ? value : "");
			handler.AppendLiteral(";");
			handler.AppendFormatted(m.A);
			handler.AppendLiteral("-");
			handler.AppendFormatted(m.B);
			handler.AppendLiteral(";");
			handler.AppendFormatted(_t.Profiles.TryGetValue(m, out string value2) ? Tr.Profile(value2) : "");
			handler.AppendLiteral(";");
			handler.AppendFormatted((_t.Length(m) * 1000.0).ToString("0.0", invariantCulture));
			handler.AppendLiteral(";");
			handler.AppendFormatted((_r != null && _r.Forces.TryGetValue(m, out var value3)) ? value3.ToString("0.000", invariantCulture) : "");
			handler.AppendLiteral(";");
			handler.AppendFormatted(((object)memberEval != null && memberEval.HasProfile) ? (memberEval.Util * 100.0).ToString("0", invariantCulture) : "");
			handler.AppendLiteral("\r\n");
			stringBuilder4.Append(ref handler);
		}
		File.WriteAllText(saveFileDialog.FileName, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		_status.Text = "Bill of materials saved: " + saveFileDialog.FileName;
	}

	private void Snijlijst()
	{
		List<CutPiece> list = Nesting.Pieces(_t, _mat, _labels, _os.Sheets);
		if (list.Count == 0)
		{
			Dlg.Show(this, "There are no sheet profiles yet (Optimize, F6).", "Cutting list", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Save cutting list",
			Filter = "CSV for Excel (*.csv)|*.csv",
			FileName = MaakBestandsnaam(_t.Title) + " cutting list.csv"
		};
		if (saveFileDialog.ShowDialog(this) == true)
		{
			File.WriteAllText(saveFileDialog.FileName, NestingWindow.CuttingListCsv(list, _os.Thickness), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			_status.Text = "Cutting list saved: " + saveFileDialog.FileName;
		}
	}

	private static string H(string s)
	{
		return WebUtility.HtmlEncode(s);
	}

	private string Svg()
	{
		if (_t.NodeCount == 0)
		{
			return "";
		}
		Func<Vec3, (double x, double y)> proj = ((_t.Dim == 2) ? ((Func<Vec3, (double, double)>)((Vec3 p) => (x: p.X, y: p.Y))) : ((Func<Vec3, (double, double)>)((Vec3 p) => (x: p.X + 0.35 * p.Y, y: p.Z + 0.25 * p.Y))));
		Dictionary<string, (double, double)> dictionary = _t.Nodes.ToDictionary((KeyValuePair<string, Vec3> kv) => kv.Key, (KeyValuePair<string, Vec3> kv) => ((double x, double y))proj(kv.Value));
		double x0 = dictionary.Values.Min(((double x, double y) p) => p.x);
		double num = dictionary.Values.Max(((double x, double y) p) => p.x);
		double y0 = dictionary.Values.Min(((double x, double y) p) => p.y);
		double num2 = dictionary.Values.Max(((double x, double y) p) => p.y);
		double num3 = 760.0;
		double hh = 380.0;
		double s = Math.Min((num3 - 80.0) / Math.Max(num - x0, 1E-06), (hh - 80.0) / Math.Max(num2 - y0, 1E-06));
		CultureInfo inv = CultureInfo.InvariantCulture;
		StringBuilder stringBuilder = new StringBuilder($"<svg viewBox='0 0 {F(num3)} {F(hh)}' xmlns='http://www.w3.org/2000/svg' style='width:100%;max-width:760px;background:#fbfcfe;border:1px solid #d9dee5;border-radius:8px'>");
		double num4 = Math.Max(_r?.MaxAbsForce ?? 1.0, 1E-09);
		foreach (Member m in _t.Members)
		{
			(double, double) tuple = S(dictionary[m.A]);
			double item = tuple.Item1;
			double item2 = tuple.Item2;
			(double, double) tuple2 = S(dictionary[m.B]);
			double item3 = tuple2.Item1;
			double item4 = tuple2.Item2;
			string value = "#34495e";
			double v = 2.4;
			MemberEval memberEval = _design?.Members.FirstOrDefault((MemberEval memberEval2) => memberEval2.Member == m);
			double value2;
			if ((object)memberEval != null && memberEval.HasProfile)
			{
				value = Hex(Kleuren.Sample(Kleuren.UtilScale, memberEval.Util));
			}
			else if (_r != null && _r.Forces.TryGetValue(m, out value2))
			{
				value = Hex(Kleuren.Sample(Kleuren.ForceScale, value2 / num4));
				v = 1.4 + 4.0 * Math.Abs(value2) / num4;
			}
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(80, 6, stringBuilder2);
			handler.AppendLiteral("<line x1='");
			handler.AppendFormatted(F(item));
			handler.AppendLiteral("' y1='");
			handler.AppendFormatted(F(item2));
			handler.AppendLiteral("' x2='");
			handler.AppendFormatted(F(item3));
			handler.AppendLiteral("' y2='");
			handler.AppendFormatted(F(item4));
			handler.AppendLiteral("' stroke='");
			handler.AppendFormatted(value);
			handler.AppendLiteral("' stroke-width='");
			handler.AppendFormatted(F(v));
			handler.AppendLiteral("' stroke-linecap='round'/>");
			stringBuilder3.Append(ref handler);
			if (_t.Members.Count <= 60 && _labels.TryGetValue(m, out string value3))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder4 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(73, 3, stringBuilder2);
				handler.AppendLiteral("<text x='");
				handler.AppendFormatted(F((item + item3) / 2.0));
				handler.AppendLiteral("' y='");
				handler.AppendFormatted(F((item2 + item4) / 2.0 - 4.0));
				handler.AppendLiteral("' font-size='9' fill='#5f6b7a' text-anchor='middle'>");
				handler.AppendFormatted(H(value3));
				handler.AppendLiteral("</text>");
				stringBuilder4.Append(ref handler);
			}
		}
		foreach (KeyValuePair<string, (double, double)> item5 in dictionary)
		{
			var (num5, num6) = S(item5.Value);
			StringBuilder stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler;
			if (_t.SupportsByNode.ContainsKey(item5.Key))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder5 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(57, 6, stringBuilder2);
				handler.AppendLiteral("<polygon points='");
				handler.AppendFormatted(F(num5));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6));
				handler.AppendLiteral(" ");
				handler.AppendFormatted(F(num5 - 8.0));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6 + 13.0));
				handler.AppendLiteral(" ");
				handler.AppendFormatted(F(num5 + 8.0));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6 + 13.0));
				handler.AppendLiteral("' fill='#9aa5b1' stroke='#4d5a66'/>");
				stringBuilder5.Append(ref handler);
			}
			if (_t.Loads.ContainsKey(item5.Key))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(107, 10, stringBuilder2);
				handler.AppendLiteral("<line x1='");
				handler.AppendFormatted(F(num5));
				handler.AppendLiteral("' y1='");
				handler.AppendFormatted(F(num6 - 40.0));
				handler.AppendLiteral("' x2='");
				handler.AppendFormatted(F(num5));
				handler.AppendLiteral("' y2='");
				handler.AppendFormatted(F(num6 - 8.0));
				handler.AppendLiteral("' stroke='#e67e22' stroke-width='2.5'/><polygon points='");
				handler.AppendFormatted(F(num5 - 5.0));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6 - 12.0));
				handler.AppendLiteral(" ");
				handler.AppendFormatted(F(num5 + 5.0));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6 - 12.0));
				handler.AppendLiteral(" ");
				handler.AppendFormatted(F(num5));
				handler.AppendLiteral(",");
				handler.AppendFormatted(F(num6 - 4.0));
				handler.AppendLiteral("' fill='#e67e22'/>");
				stringBuilder6.Append(ref handler);
			}
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder7 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(77, 2, stringBuilder2);
			handler.AppendLiteral("<circle cx='");
			handler.AppendFormatted(F(num5));
			handler.AppendLiteral("' cy='");
			handler.AppendFormatted(F(num6));
			handler.AppendLiteral("' r='3.5' fill='#fff' stroke='#2c3e50' stroke-width='1.3'/>");
			stringBuilder7.Append(ref handler);
			if (_t.NodeCount <= 60)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder8 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(53, 3, stringBuilder2);
				handler.AppendLiteral("<text x='");
				handler.AppendFormatted(F(num5 + 5.0));
				handler.AppendLiteral("' y='");
				handler.AppendFormatted(F(num6 - 6.0));
				handler.AppendLiteral("' font-size='10' fill='#2c3e50'>");
				handler.AppendFormatted(H(item5.Key));
				handler.AppendLiteral("</text>");
				stringBuilder8.Append(ref handler);
			}
		}
		stringBuilder.Append("</svg>");
		return stringBuilder.ToString();
		string F(double num7)
		{
			return num7.ToString("0.#", inv);
		}
		static string Hex(Color c)
		{
			return $"#{c.R:x2}{c.G:x2}{c.B:x2}";
		}
		(double, double) S((double x, double y) p)
		{
			return (40.0 + (p.x - x0) * s, hh - 40.0 - (p.y - y0) * s);
		}
	}

	private void Rekenverslag()
	{
		if (_t.Members.Count == 0)
		{
			_status.Text = "There is no model yet";
			return;
		}
		if (_r == null)
		{
			Oplossen();
			if (_r == null)
			{
				return;
			}
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Save calculation report",
			Filter = "Web page (*.html)|*.html",
			FileName = MaakBestandsnaam(_t.Title) + " calculation report.html"
		};
		if (saveFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		CultureInfo c = CultureInfo.InvariantCulture;
		Determinacy determinacy = _t.GetDeterminacy();
		DesignResult design = _design;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<!doctype html><html lang='en'><head><meta charset='utf-8'><title>").Append(H(_t.Title)).Append(" - calculation report</title><style>")
			.Append("body{font-family:'Segoe UI',Arial,sans-serif;color:#1f2933;max-width:920px;margin:30px auto;padding:0 20px;line-height:1.45}")
			.Append("h1{color:#0f1f3d;margin-bottom:0}h2{color:#2563eb;border-bottom:2px solid #dbe7ff;padding-bottom:4px;margin-top:28px}")
			.Append(".sub{color:#5f6b7a}table{border-collapse:collapse;width:100%;font-size:13px}th,td{padding:4px 8px;border-bottom:1px solid #e5e8ec;text-align:right}")
			.Append("th{background:#eef2f7}td:first-child,th:first-child{text-align:left}.trek{color:#c0392b}.druk{color:#1565c0}")
			.Append(".ok{color:#1e8449;font-weight:600}.nok{color:#c0392b;font-weight:600}.let{color:#b9770e}.kaart{display:inline-block;border:1px solid #d9dee5;border-radius:8px;padding:8px 14px;margin:0 8px 8px 0}")
			.Append(".kaart b{display:block;font-size:20px}@media print{body{margin:0}h2{break-after:avoid}}</style></head><body>");
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(57, 4, stringBuilder2);
		handler.AppendLiteral("<h1>");
		handler.AppendFormatted(H(_t.Title));
		handler.AppendLiteral("</h1><div class='sub'>Calculation report ");
		handler.AppendFormatted(H("Spantwerk"));
		handler.AppendLiteral(" ");
		handler.AppendFormatted(H("4.2.0"));
		handler.AppendLiteral("  ·  ");
		handler.AppendFormatted(DateTime.Now.ToString("d MMMM yyyy HH:mm", CultureInfo.GetCultureInfo("en-GB")));
		handler.AppendLiteral("</div>");
		stringBuilder3.Append(ref handler);
		int num = 1;
		if (design != null && design.AllProfiles)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(18, 1, stringBuilder2);
			handler.AppendLiteral("<h2>");
			handler.AppendFormatted(num++);
			handler.AppendLiteral(". Summary</h2>");
			stringBuilder4.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(103, 2, stringBuilder2);
			handler.AppendLiteral("<div class='kaart'>Structure mass<b>");
			handler.AppendFormatted(Gram(design.TotalMass));
			handler.AppendLiteral("</b></div><div class='kaart'>Predicted failure load<b>");
			handler.AppendFormatted(G(design.FailureLoadKg, "0"));
			handler.AppendLiteral(" kg</b></div>");
			stringBuilder5.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(96, 2, stringBuilder2);
			handler.AppendLiteral("<div class='kaart'>Efficiency<b>");
			handler.AppendFormatted(G(design.Efficiency, "0"));
			handler.AppendLiteral("×</b></div><div class='kaart'>Highest utilisation<b>");
			handler.AppendFormatted(G(design.MaxUtil * 100.0, "0"));
			handler.AppendLiteral(" %</b></div>");
			stringBuilder6.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder7 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(57, 1, stringBuilder2);
			handler.AppendLiteral("<div class='kaart'>Deflection at the load<b>");
			handler.AppendFormatted(G(design.LoadPointDeflectionMm, "0.00"));
			handler.AppendLiteral(" mm</b></div>");
			stringBuilder7.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder8 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(186, 8, stringBuilder2);
			handler.AppendLiteral("<p class='sub'>Safety factor ");
			handler.AppendFormatted(G(_as.SafetyFactor, "0.##"));
			handler.AppendLiteral(", dynamic factor ");
			handler.AppendFormatted(G(_as.DynamicFactor, "0.##"));
			handler.AppendLiteral(", self-weight ");
			handler.AppendFormatted(_as.IncludeSelfWeight ? "included" : "not included");
			handler.AppendLiteral(", ");
			handler.AppendLiteral("bolts ");
			handler.AppendFormatted(_as.Connections.BoltsPerEnd);
			handler.AppendLiteral(" × M");
			handler.AppendFormatted(_as.Connections.BoltDiameter);
			handler.AppendLiteral(" per member end. The failure load is calculated without safety factor; ");
			handler.AppendLiteral("working load = ");
			handler.AppendFormatted(G(design.WorkingLoadKg, "0"));
			handler.AppendLiteral(" kg. First to fail: ");
			handler.AppendFormatted(H(design.FirstToFail?.Label ?? "-"));
			handler.AppendLiteral(" (");
			handler.AppendFormatted(H(Tr.Governing(design.FirstToFail?.Governing)));
			handler.AppendLiteral(").</p>");
			stringBuilder8.Append(ref handler);
		}
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder9 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(16, 1, stringBuilder2);
		handler.AppendLiteral("<h2>");
		handler.AppendFormatted(num++);
		handler.AppendLiteral(". Model</h2>");
		stringBuilder9.Append(ref handler).Append(Svg());
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder10 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(109, 11, stringBuilder2);
		handler.AppendLiteral("<p>");
		handler.AppendFormatted((_t.Dim == 2) ? "2D" : "3D");
		handler.AppendLiteral(" truss with ");
		handler.AppendFormatted(determinacy.Nodes);
		handler.AppendLiteral(" nodes, ");
		handler.AppendFormatted(determinacy.Members);
		handler.AppendLiteral(" members and ");
		handler.AppendFormatted(determinacy.Reactions);
		handler.AppendLiteral(" support reactions. ");
		handler.AppendLiteral("m + r - ");
		handler.AppendFormatted(_t.Dim);
		handler.AppendLiteral("n = ");
		handler.AppendFormatted(determinacy.Members);
		handler.AppendLiteral(" + ");
		handler.AppendFormatted(determinacy.Reactions);
		handler.AppendLiteral(" - ");
		handler.AppendFormatted(determinacy.Equations);
		handler.AppendLiteral(" = ");
		handler.AppendFormatted(determinacy.Degree);
		handler.AppendLiteral(": <b>");
		handler.AppendFormatted(H(determinacy.Text));
		handler.AppendLiteral("</b>. ");
		handler.AppendLiteral("Solved with the ");
		handler.AppendFormatted(H(Tr.Method(_r.Method)));
		handler.AppendLiteral(".</p>");
		stringBuilder10.Append(ref handler);
		if (_t.Loads.Count > 0)
		{
			stringBuilder.Append("<table><tr><th>Node</th><th>Fx [kN]</th><th>Fy [kN]</th>").Append((_t.Dim == 3) ? "<th>Fz [kN]</th>" : "").Append("</tr>");
			foreach (KeyValuePair<string, Vec3> load in _t.Loads)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder11 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(36, 4, stringBuilder2);
				handler.AppendLiteral("<tr><td>");
				handler.AppendFormatted(H(load.Key));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(load.Value.X));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(load.Value.Y));
				handler.AppendLiteral("</td>");
				handler.AppendFormatted((_t.Dim == 3) ? ("<td>" + G(load.Value.Z) + "</td>") : "");
				handler.AppendLiteral("</tr>");
				stringBuilder11.Append(ref handler);
			}
			stringBuilder.Append("</table>");
		}
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder12 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(93, 1, stringBuilder2);
		handler.AppendLiteral("<h2>");
		handler.AppendFormatted(num++);
		handler.AppendLiteral(". Support reactions</h2><table><tr><th>Reaction</th><th>Node</th><th>Value [kN]</th></tr>");
		stringBuilder12.Append(ref handler);
		foreach (Reaction reaction in _r.Reactions)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder13 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(36, 3, stringBuilder2);
			handler.AppendLiteral("<tr><td>");
			handler.AppendFormatted(H(reaction.Label));
			handler.AppendLiteral("</td><td>");
			handler.AppendFormatted(H(reaction.Node));
			handler.AppendLiteral("</td><td>");
			handler.AppendFormatted(G(reaction.Value));
			handler.AppendLiteral("</td></tr>");
			stringBuilder13.Append(ref handler);
		}
		stringBuilder.Append("</table>");
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder14 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(117, 1, stringBuilder2);
		handler.AppendLiteral("<h2>");
		handler.AppendFormatted(num++);
		handler.AppendLiteral(". Member forces</h2><table><tr><th>Member</th><th>Nodes</th><th>Length [mm]</th><th>N [kN]</th><th>Type</th></tr>");
		stringBuilder14.Append(ref handler);
		foreach (Member item in _t.Members.OrderBy((Member m) => (!_labels.TryGetValue(m, out string value8)) ? "" : value8, StringComparer.Ordinal))
		{
			double num2 = (_r.Forces.TryGetValue(item, out var value) ? value : 0.0);
			string value2;
			if (num2 > 1E-09)
			{
				value2 = "trek";
			}
			else
			{
				value2 = ((num2 < -1E-09) ? "druk" : "nul");
			}
			string value3;
			if (num2 > 1E-09)
			{
				value3 = "tension";
			}
			else
			{
				value3 = ((num2 < -1E-09) ? "compression" : "zero");
			}
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder15 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(73, 8, stringBuilder2);
			handler.AppendLiteral("<tr><td>");
			handler.AppendFormatted(H(_labels.TryGetValue(item, out string value4) ? value4 : ""));
			handler.AppendLiteral("</td><td>");
			handler.AppendFormatted(H(item.A));
			handler.AppendLiteral("-");
			handler.AppendFormatted(H(item.B));
			handler.AppendLiteral("</td><td>");
			handler.AppendFormatted(G(_t.Length(item) * 1000.0, "0.0"));
			handler.AppendLiteral("</td><td class='");
			handler.AppendFormatted(value2);
			handler.AppendLiteral("'>");
			handler.AppendFormatted(G(num2));
			handler.AppendLiteral("</td><td class='");
			handler.AppendFormatted(value2);
			handler.AppendLiteral("'>");
			handler.AppendFormatted(value3);
			handler.AppendLiteral("</td></tr>");
			stringBuilder15.Append(ref handler);
		}
		stringBuilder.Append("</table>");
		if (design != null && design.Members.Any((MemberEval x) => x.HasProfile))
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder16 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(32, 1, stringBuilder2);
			handler.AppendLiteral("<h2>");
			handler.AppendFormatted(num++);
			handler.AppendLiteral(". Profiles and strength</h2>");
			stringBuilder16.Append(ref handler);
			stringBuilder.Append("<p class='sub'>Tension: yielding A fy and net section 0.9 Anet fu / 1.25 (eccentric end connection of open sections). Compression: buckling χ A fy with χ from λ = Lcr / i, local plate buckling (effective area), torsional-flexural buckling of open sections, joint eccentricity; slenderness max. 180 (compression) / 250 (tension). Bolts: shear 0.6 fub As / 1.25 and bearing 2.5 αb fu d t / 1.25.</p>");
			stringBuilder.Append("<table><tr><th>Member</th><th>Profile</th><th>Metal</th><th>N [kN]</th><th>λ</th><th>χ</th><th>Capacity [kN]</th><th>Bolts [kN]</th><th>Utilisation</th><th>Governing</th><th>Mass [g]</th></tr>");
			foreach (MemberEval item2 in design.Members.OrderBy((MemberEval x) => x.Label, StringComparer.Ordinal))
			{
				if (!item2.HasProfile)
				{
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder17 = stringBuilder2;
					handler = new StringBuilder.AppendInterpolatedStringHandler(62, 1, stringBuilder2);
					handler.AppendLiteral("<tr><td>");
					handler.AppendFormatted(H(item2.Label));
					handler.AppendLiteral("</td><td colspan='10' class='nok'>no profile</td></tr>");
					stringBuilder17.Append(ref handler);
					continue;
				}
				string value5;
				if (item2.Ok)
				{
					value5 = ((item2.Util > 0.85) ? "let" : "ok");
				}
				else
				{
					value5 = "nok";
				}
				ToetsResultaat check = item2.Check;
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder18 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(119, 12, stringBuilder2);
				handler.AppendLiteral("<tr><td>");
				handler.AppendFormatted(H(item2.Label));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(H(Tr.ProfileShort(item2.Profile)));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(H(Tr.MaterialShort(item2.Material)));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(item2.N));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(check.Lam, "0"));
				handler.AppendLiteral("</td>");
				handler.AppendLiteral("<td>");
				handler.AppendFormatted(G(check.Chi));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(check.Cap, "0.00"));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(((object)item2.Connection == null) ? "-" : G(item2.Connection.Capacity, "0.00"));
				handler.AppendLiteral("</td>");
				handler.AppendLiteral("<td class='");
				handler.AppendFormatted(value5);
				handler.AppendLiteral("'>");
				handler.AppendFormatted(G(item2.Util * 100.0, "0"));
				handler.AppendLiteral(" %</td><td>");
				handler.AppendFormatted(H(Tr.Governing(item2.Governing)));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(item2.Mass * 1000.0, "0.0"));
				handler.AppendLiteral("</td></tr>");
				stringBuilder18.Append(ref handler);
			}
			stringBuilder.Append("</table><h3>Bill of materials</h3><table><tr><th>Profile</th><th>Material</th><th>Number</th><th>Length [m]</th><th>Mass [kg]</th></tr>");
			foreach (StukRegel item3 in StukRegels())
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder19 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(54, 5, stringBuilder2);
				handler.AppendLiteral("<tr><td>");
				handler.AppendFormatted(H(item3.Profiel));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(H(item3.Materiaal));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(item3.Aantal);
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(item3.Lengte));
				handler.AppendLiteral("</td><td>");
				handler.AppendFormatted(G(item3.Massa));
				handler.AppendLiteral("</td></tr>");
				stringBuilder19.Append(ref handler);
			}
			stringBuilder.Append("</table>");
			List<CutPiece> list = Nesting.Pieces(_t, _mat, _labels, _os.Sheets);
			if (list.Count > 0)
			{
				NestingResult nestingResult = Nesting.Nest(list, _os.Sheets);
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder20 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(64, 3, stringBuilder2);
				handler.AppendLiteral("<h3>Sheets</h3><p>");
				handler.AppendFormatted(nestingResult.Fits ? "<span class='ok'>Fits on the available sheets.</span>" : "<span class='nok'>Does not fit on the available sheets.</span>");
				handler.AppendLiteral(" ");
				handler.AppendLiteral("Steel strips ");
				handler.AppendFormatted(G(nestingResult.Area(alu: false) / 10000.0, "0"));
				handler.AppendLiteral(" cm², aluminium strips ");
				handler.AppendFormatted(G(nestingResult.Area(alu: true) / 10000.0, "0"));
				handler.AppendLiteral(" cm².</p>");
				stringBuilder20.Append(ref handler);
			}
		}
		Requirements eisen = _t.Eisen;
		if (eisen != null)
		{
			double? voorspeldKg = ((design != null && design.AllProfiles && !double.IsInfinity(design.FailureLoadKg)) ? new double?(design.FailureLoadKg) : ((double?)null));
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder21 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(107, 3, stringBuilder2);
			handler.AppendLiteral("<h2>");
			handler.AppendFormatted(num++);
			handler.AppendLiteral(". Project requirements ");
			handler.AppendFormatted(H(eisen.Project));
			handler.AppendLiteral("</h2><p>");
			handler.AppendFormatted(H(eisen.Opdracht));
			handler.AppendLiteral("</p><table><tr><th>Requirement</th><th>Outcome</th><th>Details</th></tr>");
			stringBuilder21.Append(ref handler);
			foreach (RequirementCheck item4 in eisen.Check(_t, voorspeldKg, (design != null && design.AllProfiles) ? new double?(design.LoadPointDeflectionMm) : ((double?)null)))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder22 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(69, 4, stringBuilder2);
				handler.AppendLiteral("<tr><td>");
				handler.AppendFormatted(H(Tr.Requirement(item4.Name)));
				handler.AppendLiteral("</td><td class='");
				string value6;
				if (item4.Ok)
				{
					value6 = "ok";
				}
				else
				{
					value6 = (item4.IsWarning ? "let" : "nok");
				}
				handler.AppendFormatted(value6);
				handler.AppendLiteral("'>");
				string value7;
				if (item4.Ok)
				{
					value7 = "meets";
				}
				else
				{
					value7 = (item4.IsWarning ? "attention" : "does not meet");
				}
				handler.AppendFormatted(value7);
				handler.AppendLiteral("</td><td style='text-align:left'>");
				handler.AppendFormatted(H(item4.Text));
				handler.AppendLiteral("</td></tr>");
				stringBuilder22.Append(ref handler);
			}
			stringBuilder.Append("</table>");
			if (eisen.Aannames.Count > 0)
			{
				stringBuilder.Append("<p class='sub'><b>Assumptions:</b> ").Append(H(string.Join(" ", eisen.Aannames))).Append("</p>");
			}
		}
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder23 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(127, 1, stringBuilder2);
		handler.AppendLiteral("<p class='sub' style='margin-top:30px'>Made with ");
		handler.AppendFormatted(H("Spantwerk"));
		handler.AppendLiteral(". Print as PDF: Ctrl+P in the browser, choose 'Save as PDF'.</p></body></html>");
		stringBuilder23.Append(ref handler);
		File.WriteAllText(saveFileDialog.FileName, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		_status.Text = "Calculation report saved: " + saveFileDialog.FileName;
		try
		{
			Process.Start(new ProcessStartInfo(saveFileDialog.FileName)
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
		}
		string G(double v, string f = "0.000")
		{
			return v.ToString(f, c);
		}
	}

	private Border MaakLint()
	{
		_knop3D = Stijl.Schakel("\ue7b3", "3D view", "Switch between the 2D drawing and the 3D view (F3)", () =>
		{
			Wissel3D(_knop3D.IsChecked == true);
		});
		_knopSym = Aan("\ue8ab", "Symmetry", "Mirror axis (dashed line): every node and member you draw is mirrored; dragging moves both (M)", AppSettings.Current.Symmetry, ZetSymmetrie);
		_knopAuto = Aan("\ue91f", "Auto-\nconnect", "New nodes are connected to the nearest nodes automatically", AppSettings.Current.AutoConnect, (bool v) =>
		{
			_canvas.AutoConnect = v;
			AppSettings.Current.AutoConnect = v;
			AppSettings.Current.Save();
		});
		_knopDoorbuig = Aan("\ue8ad", "Show\ndeflection", "Show the deformed shape (exaggerated) next to the original", start: false, ZetDoorbuiging);
		_knopAnim = Aan("\ue768", "Animate", "Animate the deflection from unloaded to loaded", start: false, (bool v) =>
		{
			if (v)
			{
				StartAnimatie();
			}
			else
			{
				StopAnimatie();
			}
		});
		StackPanel item = Rij(new UIElement[5]
		{
			Stijl.Groep("File", Stijl.Knop("\ue80f", "Start", "Start screen: new, templates, simulations, recent files", ToonWelkom), Stijl.Knop("\ue710", "New", "New 2D truss (Ctrl+N)", () =>
			{
				Nieuw(2);
			}), Stijl.Knop("\ue8e5", "Open", "Open a project (.vwp) (Ctrl+O)", Openen), Stijl.Knop("\ue74e", "Save", "Save (Ctrl+S)", () =>
			{
				Opslaan(als: false);
			})),
			Stijl.Groep("Draw", Modus(EditMode.Select, "\ue8b0", "Select", "Click a node or member to see or change it; drag a node to move it (Esc)"), Modus(EditMode.Node, "\ue91f", "Node", "Click in the grid to place a node (snaps to grid, nodes and alignment guides)"), Modus(EditMode.Member, "\ue7ad", "Member", "Click node after node to connect them; Shift = 15° steps; Esc stops"), Modus(EditMode.Support, "\ue81e", "Support", "Click a node to choose its support (pinned, roller)"), Modus(EditMode.Load, "\ue74b", "Load", "Click a node to enter the load (kN or kg)"), Modus(EditMode.Delete, "\ue74d", "Delete", "Click a node or member to delete it")),
			Stijl.Groep("Drawing aids", Stijl.Knop("\ue945", "Auto\nmembers", "Connect all nodes automatically (triangulation, skips the keep-clear space)  (A)", () =>
			{
				AutoStaven(minimaal: false);
			}, groot: true, accent: true), _knopSym, _knopAuto, Stijl.Stapel(Stijl.Knop("\ue945", "Minimal members", "Only the members needed for a stable, statically determinate truss", () =>
			{
				AutoStaven(minimaal: true);
			}, groot: false), Stijl.Knop("\ue8ab", "Mirror model", "Make the model symmetric about the axis (adds the missing mirror nodes and members)", SpiegelModel, groot: false), Stijl.Knop("\ue713", "Symmetry axis...", "Set the x position of the symmetry axis", DlgSymmetrieAs, groot: false)), Stijl.Keuze("Snap", SnapKeuzes, AppSettings.Current.Snap, ZetSnap, "Grid snap step", 86.0)),
			Stijl.Groep("Edit", Stijl.Stapel(Stijl.Knop("\ue7a7", "Undo", "Undo (Ctrl+Z)", Ongedaan, groot: false), Stijl.Knop("\ue7a6", "Redo", "Redo (Ctrl+Y)", Opnieuw, groot: false), Stijl.Knop("\ue8ac", "Tidy names", "Rename nodes logically (S = support, T = top, B = bottom), left to right", HernoemKnopen, groot: false)), Stijl.Stapel(Stijl.Knop("\ue91f", "Add node...", "Add a node by coordinates", DlgKnoopToevoegen, groot: false), Stijl.Knop("\ue7ad", "Add member...", "Add a member between two nodes", DlgStaafToevoegen, groot: false), Stijl.Knop("\ue8ec", "Title...", "Title of the model", DlgTitel, groot: false))),
			Stijl.Groep("Model", Stijl.Knop("\ue8fd", "Truss\ngenerator", "Warren, Pratt, Howe, K-truss, Fink, arch ...", DlgGenerator), Stijl.Knop("\ue7f8", "2D to 3D", "Turn the 2D truss into a 3D model: trusses side by side with purlins and bracing", DlgNaar3D))
		});
		StackPanel item2 = Rij(new UIElement[4]
		{
			Stijl.Groep("Analysis", Stijl.Knop("\ue768", "Solve", "Member forces, reactions, utilisation, failure load and deflection (F5)", Oplossen, groot: true, accent: true), Stijl.Knop("\ue946", "Model\ncheck", "Statically determinate? Loose nodes? (m + r - 2n)", Modelcontrole)),
			Stijl.Groep("Loads & safety", Stijl.Knop("\ue713", "Settings", "Safety factor, dynamic factor, self-weight, deflection limit, bolts", DlgInstellingen), Stijl.Knop("\ue74b", "Test load", "Put the project test load (kg) on the load point", DlgTestlast)),
			Stijl.Groep("Deflection", _knopDoorbuig, _knopAnim, Stijl.Keuze("Scale", SchaalKeuzes, "Auto", ZetSchaal, "How much the deformation is exaggerated", 92.0)),
			Stijl.Groep("Requirements", Stijl.Knop("\ue73e", "Check\nrequirements", "Check build space, free space, base plates, load point, strip length, load capacity and deflection", EisenToetsen), Stijl.Knop("\ue7ad", "Edit\ndimensions", "Dimensions of the test rig (mm)", DlgEisenAanpassen))
		});
		StackPanel item3 = Rij(new UIElement[3]
		{
			Stijl.Groep("Profiles", Stijl.Knop("\ue945", "Optimize\n(lightest)", "For every member the lightest profile: steel and aluminium, strip / L / U / box / 2L / 2U (F6)", DlgOptimaliseer, groot: true, accent: true), Stijl.Stapel(Stijl.Knop("\ue8b9", "Same profile for all...", "Give every member one profile", () =>
			{
				DlgProfielToewijzen(null);
			}, groot: false), Stijl.Knop("\ue80a", "Standard sections...", "Tubes and hollow sections (CHS / SHS / RHS) or the fixed sheet list", DlgMateriaal, groot: false), Stijl.Knop("\ue74d", "Clear profiles", "Remove all chosen profiles", ProfielenWissen, groot: false))),
			Stijl.Groep("Design search", Stijl.Knop("\ue9d9", "Simulation\nlab", "Test the project trusses with different profiles, or search all layouts for the lightest design", () =>
			{
				OpenSimLab(_t.Eisen?.Project);
			})),
			Stijl.Groep("Manufacturing", Stijl.Knop("\ue7c3", "Cutting\nplan", "Strips nested on the steel and aluminium sheet, cutting and folding list", ToonSnijplan), Stijl.Knop("\ue713", "Sheets...", "Size and number of the available sheets", DlgPlaten))
		});
		StackPanel item4 = Rij(new UIElement[4]
		{
			Stijl.Groep("View", _knop3D, Stijl.Knop("\ue740", "Fit all", "Zoom so the whole model is visible (F)", AllesPassend)),
			Stijl.Groep("Colour", Stijl.Keuze("Colour members by", KleurKeuzes, _canvas.ColorBy.ToString(), ZetKleur, "Utilisation = heat map of how hard each member works")),
			Stijl.Groep("Show", Aan("\ue8ec", "Labels", "Node names and member labels", start: true, (bool v) =>
			{
				_canvas.ToonLabels = v;
				_canvas.InvalidateVisual();
			}), Aan("\ue8ac", "Member\nnames", "Member names (TC1, D3 ...)", start: true, (bool v) =>
			{
				_canvas.ShowMemberNames = v;
				_canvas.InvalidateVisual();
			}), Aan("\ue768", "Forces", "Member forces / utilisation and reactions", start: true, (bool v) =>
			{
				_canvas.ToonKrachten = v;
				_canvas.InvalidateVisual();
			}), Aan("\ue73e", "Require-\nments", "Build space, keep-clear space, base plates and load point", start: true, (bool v) =>
			{
				_canvas.ToonEisen = v;
				_canvas.InvalidateVisual();
			}), Aan("\ue8b9", "Profiles", "Members in their profile size, with a cross-section symbol (2D) or real shape (3D)", start: true, (bool v) =>
			{
				_canvas.ShowProfiles = v;
				_view3d.ToonProfielen = v;
				_canvas.InvalidateVisual();
				if (_toon3D)
				{
					_view3d.Toon(_t, _r);
				}
			}), Aan("\ue7f8", "Test rig\nin 3D", "Pallet, base plates, bolts and keep-clear volume in the 3D view", start: true, (bool v) =>
			{
				_view3d.ShowEnvironment = v;
				if (_toon3D)
				{
					_view3d.Toon(_t, _r);
				}
			}), Aan("\ue91f", "Bolts &\ngussets", "3D: gusset plates, bolts, washers and nuts at every joint (bolt size and number from Loads & safety)", start: true, (bool v) =>
			{
				_view3d.ShowJoints = v;
				if (_toon3D)
				{
					_view3d.Toon(_t, _r);
				}
			})),
			Stijl.Groep("Background", Stijl.Keuze("Environment", AchtergrondKeuzes, _canvas.Backdrop.ToString(), ZetAchtergrond, "Scene behind the truss", 110.0), Stijl.Knop("\ue91b", "Image...", "Use your own picture (photo of the test rig, a greenhouse ...) as background", DlgAchtergrondAfbeelding))
		});
		StackPanel item5 = Rij(new UIElement[3]
		{
			Stijl.Groep("Report", Stijl.Knop("\ue8a5", "Calculation\nreport", "Web page with drawing, forces, profiles, utilisation, failure load and requirements (print as PDF)", Rekenverslag, groot: true, accent: true), Stijl.Knop("\ue80a", "Bill of\nmaterials", "Per profile: count, total length and mass (CSV for Excel)", Stuklijst), Stijl.Knop("\ue7c3", "Cutting\nlist", "Strips to cut and fold (CSV)", Snijlijst)),
			Stijl.Groep("Export", Stijl.Knop("\ue72d", "Solid-\nWorks", "STEP file with the profiles as solids and a macro with the centre lines", OpslaanSolidWorks)),
			Stijl.Groep("Help", Stijl.Knop("\ue946", "How it\nworks", "Short guide", () =>
			{
				ToonUitleg(gevraagd: true);
			}), Stijl.Knop("\ue8ec", "Shortcuts", "Keyboard shortcuts", Sneltoetsen), Stijl.Knop("\ue946", "About", "About Spantwerk", Over))
		});
		StackPanel item6 = Rij(new UIElement[4]
		{
			Stijl.Groep("Language", Stijl.Keuze("Interface language", Lang.Names, Lang.Dutch ? "Nederlands" : "English", ZetTaal, "English / Nederlands", 130.0)),
			Stijl.Groep("Start-up", Aan("\ue80f", "Show start screen", "Show the start screen when the program starts", AppSettings.Current.ShowWelcome, (bool v) =>
			{
				AppSettings.Current.ShowWelcome = v;
				AppSettings.Current.Save();
			}), Aan("\ue946", "Show guide", "Show the 'How it works' guide when the program starts", AppSettings.Current.ShowHowItWorks, (bool v) =>
			{
				AppSettings.Current.ShowHowItWorks = v;
				AppSettings.Current.Save();
			})),
			Stijl.Groep("Defaults", Stijl.Knop("\ue713", "Loads &\nsafety...", "Safety factor, dynamic factor, self-weight, deflection limit, bolts", DlgInstellingen), Stijl.Knop("\ue7c3", "Sheets\n...", "Size and number of the available sheets", DlgPlaten)),
			Stijl.Groep("Program", Stijl.Knop("\ue7a7", "Reset\nsettings", "Back to the default settings (language, start screen, background, colours)", HerstelInstellingen), Stijl.Knop("\ue8e5", "Settings\nfolder", "Open the folder with settings.json", () =>
			{
				string text2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spantwerk");
				Directory.CreateDirectory(text2);
				Process.Start(new ProcessStartInfo(text2)
				{
					UseShellExecute = true
				});
			}))
		});
		TabControl tabControl = new TabControl
		{
			Background = Stijl.Paneel,
			BorderThickness = new Thickness(0.0, 1.0, 0.0, 0.0),
			BorderBrush = Stijl.Rand,
			Padding = new Thickness(2.0, 4.0, 2.0, 0.0)
		};
		(string, UIElement)[] array = new (string, UIElement)[6]
		{
			("Design", item),
			("Analysis", item2),
			("Optimize", item3),
			("View", item4),
			("Report", item5),
			("Settings", item6)
		};
		for (int num = 0; num < array.Length; num++)
		{
			var (text, content) = array[num];
			tabControl.Items.Add(new TabItem
			{
				Header = new TextBlock
				{
					Text = text,
					FontSize = 13.0,
					Margin = new Thickness(8.0, 1.0, 8.0, 1.0)
				},
				Content = new ScrollViewer
				{
					Content = content,
					HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
					VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
				}
			});
		}
		return new Border
		{
			Child = tabControl,
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(0.0, 0.0, 0.0, 1.0),
			Padding = new Thickness(4.0, 2.0, 4.0, 2.0)
		};
		static ToggleButton Aan(string glyph, string tekst, string tip, bool start, Action<bool> zet, bool groot = true)
		{
			ToggleButton b = null;
			b = Stijl.Schakel(glyph, tekst, tip, () =>
			{
				zet(b.IsChecked == true);
			}, groot);
			b.IsChecked = start;
			return b;
		}
		ToggleButton Modus(EditMode m, string glyph, string tekst, string tip)
		{
			ToggleButton toggleButton = Stijl.Schakel(glyph, tekst, tip, () =>
			{
				ZetModus(m);
			});
			_modeKnoppen[m] = toggleButton;
			return toggleButton;
		}
		static StackPanel Rij(UIElement[] groepen)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			foreach (UIElement element in groepen)
			{
				stackPanel.Children.Add(element);
			}
			return stackPanel;
		}
	}

	private void ZetTaal(string naam)
	{
		WisselTaal((naam == "Nederlands") ? "nl" : "en");
	}

	private void WisselTaal(string code)
	{
		if (!(code == AppSettings.Current.Language))
		{
			AppSettings.Current.Language = code;
			AppSettings.Current.Save();
			Herstart(houdModel: true);
		}
	}

	private void Herstart(bool houdModel = false)
	{
		List<string> list = new List<string>();
		if (houdModel && (_t.NodeCount > 0 || _pad != null))
		{
			string text = Path.Combine(Path.GetTempPath(), $"spantwerk_restore_{Environment.ProcessId}.vwp");
			VwpFile.Save(text, _t);
			list.Add("--restore");
			list.Add(text);
			list.Add(_pad ?? "");
			list.Add(_gewijzigd ? "1" : "0");
			WelcomeScreen? welkom = _welkom;
			list.Add((welkom != null && welkom.Visibility == Visibility.Visible) ? "welcome" : "editor");
		}
		else if (!MagWeggooien())
		{
			return;
		}
		_gewijzigd = false;
		string processPath = Environment.ProcessPath;
		if (processPath != null)
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(processPath);
			foreach (string item in list)
			{
				processStartInfo.ArgumentList.Add(item);
			}
			Process.Start(processStartInfo);
		}
		Application.Current.Shutdown();
	}

	public void Herstel(string tmp, string pad, bool gewijzigd, bool welkom)
	{
		try
		{
			Truss truss = VwpFile.Load(tmp);
			ZetModel(truss, string.IsNullOrEmpty(pad) ? null : pad, Lang.T("Language changed"));
			_gewijzigd = gewijzigd;
			if (truss.Members.Count > 0 && truss.Loads.Count > 0)
			{
				Oplossen(stil: true);
			}
			Vernieuw();
			_startMetWelkom = welkom;
			_uitlegGetoond = true;
		}
		catch (Exception)
		{
		}
		try
		{
			File.Delete(tmp);
		}
		catch (Exception)
		{
		}
	}

	private void HerstelInstellingen()
	{
		if (Dlg.Show(this, Lang.T("Reset all settings to their defaults? The program restarts."), "Spantwerk", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
		{
			List<string> recentFiles = AppSettings.Current.RecentFiles.ToList();
			AppSettings appSettings = new AppSettings();
			appSettings.RecentFiles = recentFiles;
			appSettings.Save();
			Herstart();
		}
	}

	private void ZetKleur(string s)
	{
		if (Enum.TryParse<ColorMode>(s, out var result))
		{
			TrussCanvas2D canvas = _canvas;
			ColorMode colorBy = (_view3d.ColorBy = result);
			canvas.ColorBy = colorBy;
			AppSettings.Current.ColorMode = s;
			AppSettings.Current.Save();
			_canvas.InvalidateVisual();
			if (_toon3D)
			{
				_view3d.Toon(_t, _r);
			}
			if (result == ColorMode.Utilisation && _r == null && _t.Members.Count > 0)
			{
				Oplossen(stil: true);
			}
		}
	}

	private void ZetAchtergrond(string s)
	{
		if (!Enum.TryParse<Backdrop>(s, out var result))
		{
			return;
		}
		if (result == Backdrop.Image && _canvas.BackdropImage == null)
		{
			DlgAchtergrondAfbeelding();
			return;
		}
		TrussCanvas2D canvas = _canvas;
		Backdrop backdrop = (_view3d.Backdrop = result);
		canvas.Backdrop = backdrop;
		AppSettings.Current.Backdrop = s;
		AppSettings.Current.Save();
		_canvas.InvalidateVisual();
		if (_toon3D)
		{
			_view3d.Toon(_t, _r);
		}
	}

	private void LaadAchtergrondAfbeelding()
	{
		AppSettings current = AppSettings.Current;
		if (current.BackdropImage == null || !File.Exists(current.BackdropImage))
		{
			return;
		}
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.UriSource = new Uri(current.BackdropImage);
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_canvas.BackdropImage = bitmapImage;
			double[] backdropImageRect = current.BackdropImageRect;
			if (backdropImageRect.Length == 4)
			{
				_canvas.BackdropRect = new Rect(backdropImageRect[0], backdropImageRect[1], Math.Max(backdropImageRect[2], 0.01), Math.Max(backdropImageRect[3], 0.01));
			}
		}
		catch (Exception)
		{
			_canvas.BackdropImage = null;
		}
	}

	private void DlgAchtergrondAfbeelding()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Title = "Background image",
			Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
		};
		if (openFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		double[] backdropImageRect = AppSettings.Current.BackdropImageRect;
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Place the background image", new Veld[4]
		{
			new Veld("x", "Left edge x [mm]", InvoerVenster.Tekst(backdropImageRect[0] * 1000.0)),
			new Veld("y", "Bottom edge y [mm]", InvoerVenster.Tekst(backdropImageRect[1] * 1000.0)),
			new Veld("w", "Width [mm]", InvoerVenster.Tekst(backdropImageRect[2] * 1000.0)),
			new Veld("h", "Height [mm]", InvoerVenster.Tekst(backdropImageRect[3] * 1000.0))
		}, "The image is stretched over this rectangle in model coordinates, so you can line it up with a photo of the test rig.");
		if (dictionary != null)
		{
			try
			{
				AppSettings.Current.BackdropImageRect = new double[4]
				{
					InvoerVenster.Getal(dictionary["x"]) / 1000.0,
					InvoerVenster.Getal(dictionary["y"]) / 1000.0,
					InvoerVenster.Getal(dictionary["w"]) / 1000.0,
					InvoerVenster.Getal(dictionary["h"]) / 1000.0
				};
			}
			catch (FormatException)
			{
				return;
			}
			AppSettings.Current.BackdropImage = openFileDialog.FileName;
			AppSettings.Current.Save();
			LaadAchtergrondAfbeelding();
			if (_canvas.BackdropImage == null)
			{
				Dlg.Show(this, "This image could not be read.", "Background", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			_canvas.Backdrop = Backdrop.Image;
			AppSettings.Current.Backdrop = "Image";
			AppSettings.Current.Save();
			_canvas.InvalidateVisual();
		}
	}

	private void ZetSnap(string s)
	{
		_canvas.SnapStep = ((s == "Auto") ? ((double?)null) : new double?(double.Parse(s.Split(' ')[0]) / 1000.0));
		AppSettings.Current.Snap = s;
		AppSettings.Current.Save();
	}

	private void ZetSymmetrie(bool aan)
	{
		_canvas.Symmetry = aan;
		if (_knopSym != null)
		{
			_knopSym.IsChecked = aan;
		}
		AppSettings.Current.Symmetry = aan;
		AppSettings.Current.Save();
		_canvas.InvalidateVisual();
		_status.Text = (aan ? $"Symmetry on: axis at x = {_canvas.Axis * 1000.0:0} mm. Everything you draw is mirrored." : "Symmetry off");
	}

	private void DlgSymmetrieAs()
	{
		Veld[] array = new Veld[1];
		double? symmetryX = _canvas.SymmetryX;
		string text;
		if (symmetryX.HasValue)
		{
			double valueOrDefault = symmetryX.GetValueOrDefault();
			text = InvoerVenster.Tekst(valueOrDefault * 1000.0);
		}
		else
		{
			text = "";
		}
		array[0] = new Veld("x", "Axis position x [mm] (empty = centre of the build space / model)", text);
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Symmetry axis", array);
		if (dictionary != null)
		{
			try
			{
				_canvas.SymmetryX = (string.IsNullOrWhiteSpace(dictionary["x"]) ? ((double?)null) : new double?(InvoerVenster.Getal(dictionary["x"]) / 1000.0));
			}
			catch (FormatException)
			{
				return;
			}
			ZetSymmetrie(aan: true);
		}
	}

	private void SpiegelModel()
	{
		if (_t.Dim != 2 || _t.NodeCount == 0)
		{
			_status.Text = "Mirroring works on a 2D model";
			return;
		}
		Snapshot();
		double axis = _canvas.Axis;
		int num = 0;
		int num2 = 0;
		foreach (KeyValuePair<string, Vec3> item in _t.Nodes.ToList())
		{
			if (!(Math.Abs(item.Value.X - axis) < 1E-06) && _canvas.NodeAtWorld(2.0 * axis - item.Value.X, item.Value.Y) == null)
			{
				string name = _t.NewNodeName();
				_t.AddNode(name, 2.0 * axis - item.Value.X, item.Value.Y);
				num++;
			}
		}
		foreach (KeyValuePair<string, string> item2 in _t.SupportsByNode.ToList())
		{
			string text = _canvas.MirrorOf(item2.Key);
			if (text != null && !_t.SupportsByNode.ContainsKey(text))
			{
				_t.AddSupport(text, item2.Value);
			}
		}
		foreach (Member item3 in _t.Members.ToList())
		{
			string text2 = _canvas.MirrorOf(item3.A);
			if (text2 == null)
			{
				continue;
			}
			string text3 = _canvas.MirrorOf(item3.B);
			if (text3 != null && !_t.FindMember(text2, text3).HasValue && _t.AddMember(text2, text3))
			{
				if (_t.Profiles.TryGetValue(item3, out string value))
				{
					_t.Profiles[_t.FindMember(text2, text3).Value] = value;
				}
				num2++;
			}
		}
		NaWijziging($"Mirrored about x = {axis * 1000.0:0} mm: {num} node(s) and {num2} member(s) added");
	}

	private void AutoStaven(bool minimaal)
	{
		if (_t.NodeCount < 2)
		{
			_status.Text = "Place at least two nodes first (Node), then press Auto members";
			return;
		}
		Snapshot();
		AutoMembers.Outcome outcome = AutoMembers.Apply(_t, minimaal);
		if (outcome.Added == 0)
		{
			_undo.RemoveAt(_undo.Count - 1);
			_status.Text = (outcome.Stable ? "Nothing to add: the truss is already connected and stable" : outcome.Text);
			return;
		}
		NaWijziging((minimaal ? "Minimal members: " : "Auto members: ") + outcome.Text);
		if (outcome.Stable && _t.Loads.Count > 0)
		{
			Oplossen(stil: true);
		}
	}

	private void HernoemKnopen()
	{
		if (_t.NodeCount != 0)
		{
			Snapshot();
			_t.RenameNodes(Naming.LogicalNodeNames(_t));
			_canvas.ClearSelection();
			NaWijziging("Nodes renamed: S = support, T = top chord, B = bottom chord, N = other (left to right)");
		}
	}

	private void DlgOplegging(string knoop)
	{
		List<string> list = Supports.Table(_t.Dim).Keys.Select(Tr.Support).ToList();
		list.Insert(0, "(none)");
		_t.SupportsByNode.TryGetValue(knoop, out string value);
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Support " + knoop, new Veld[1]
		{
			new Veld("type", "Type", (value == null) ? list[1] : Tr.Support(value), list.ToArray())
		}, (_t.Dim == 2) ? "Pinned: Rx and Ry; roller (slides horizontally): only Ry; roller (slides vertically): only Rx." : "Pinned: Rx, Ry, Rz; roller (z fixed only): only Rz; roller along an axis: free along that axis.");
		if (dictionary == null)
		{
			return;
		}
		Snapshot();
		string type = Tr.SupportKey(dictionary["type"]);
		List<string> list2 = new List<string> { knoop };
		if (_canvas.Symmetry)
		{
			string text = _canvas.MirrorOf(knoop);
			if (text != null && text != knoop)
			{
				list2.Add(text);
			}
		}
		foreach (string item in list2)
		{
			if (dictionary["type"] == "(none)")
			{
				_t.SupportsByNode.Remove(item);
			}
			else
			{
				_t.AddSupport(item, type);
			}
		}
		NaWijziging((dictionary["type"] == "(none)") ? ("Support " + knoop + " removed") : ("Support " + string.Join(" and ", list2) + ": " + dictionary["type"]));
	}

	private void DlgBelasting(string knoop)
	{
		_t.Loads.TryGetValue(knoop, out var value);
		List<Veld> list = new List<Veld>
		{
			new Veld("fx", "Fx [kN] (+ = to the right)", InvoerVenster.Tekst(value.X)),
			new Veld("fy", (_t.Dim == 2) ? "Fy [kN] (- = down)" : "Fy [kN]", InvoerVenster.Tekst(value.Y))
		};
		if (_t.Dim == 3)
		{
			list.Add(new Veld("fz", "Fz [kN] (- = down)", InvoerVenster.Tekst(value.Z)));
		}
		list.Add(new Veld("kg", "or: mass [kg] downward (overrides, empty = not used)", ""));
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Load on " + knoop, list, "70 kg = 70 × 9.81 / 1000 = 0.687 kN. All 0 = remove the load.");
		if (dictionary == null)
		{
			return;
		}
		try
		{
			double num = InvoerVenster.Getal(dictionary["fx"]);
			double num2 = InvoerVenster.Getal(dictionary["fy"]);
			double num3 = ((_t.Dim == 3) ? InvoerVenster.Getal(dictionary["fz"]) : 0.0);
			if (!string.IsNullOrWhiteSpace(dictionary["kg"]))
			{
				double num4 = (0.0 - InvoerVenster.Getal(dictionary["kg"])) * 9.81 / 1000.0;
				num = 0.0;
				if (_t.Dim == 2)
				{
					num2 = num4;
					num3 = 0.0;
				}
				else
				{
					num2 = 0.0;
					num3 = num4;
				}
			}
			Snapshot();
			_t.AddLoad(knoop, num, num2, num3);
			NaWijziging($"Load on {knoop}: ({num:0.###}; {num2:0.###}; {num3:0.###}) kN");
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter numbers.", "Load", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void DlgTestlast()
	{
		if (_t.NodeCount == 0)
		{
			return;
		}
		double v = _t.Eisen?.Massa ?? 70.0;
		string text = null;
		Requirements eisen = _t.Eisen;
		if (eisen != null)
		{
			LoadPoint lp = eisen.Lastpunt;
			text = (from kv in _t.Nodes
				where Math.Abs(((_t.Dim == 3) ? kv.Value.X : kv.Value.X) - lp.X) <= lp.Dx + 1E-06
				orderby Math.Abs(kv.Value.X - lp.X), (_t.Dim != 3) ? kv.Value.Y : kv.Value.Z
				select kv.Key).FirstOrDefault();
		}
		if (text == null)
		{
			text = _canvas.SelectedNode;
		}
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Test load", new Veld[3]
		{
			new Veld("kg", "Mass [kg]", InvoerVenster.Tekst(v)),
			new Veld("n", "Node", text ?? _t.NodeNames[0], _t.NodeNames.ToArray()),
			new Veld("w", "Remove other loads", "yes", Veld.JaNee)
		}, "Puts the test mass as a downward point load on one node. Self-weight, safety and dynamic factors are set under Settings.");
		if (dictionary == null)
		{
			return;
		}
		try
		{
			double num = (0.0 - InvoerVenster.Getal(dictionary["kg"])) * 9.81 / 1000.0;
			Snapshot();
			if (dictionary["w"] == "yes")
			{
				_t.Loads.Clear();
			}
			if (_t.Dim == 2)
			{
				_t.AddLoad(dictionary["n"], 0.0, num);
			}
			else
			{
				_t.AddLoad(dictionary["n"], 0.0, 0.0, num);
			}
			NaWijziging("Test load " + dictionary["kg"] + " kg on " + dictionary["n"]);
			Oplossen(stil: true);
		}
		catch (FormatException)
		{
		}
	}

	private void DlgKnoopBewerken(string knoop)
	{
		if (!_t.HasNode(knoop))
		{
			return;
		}
		Vec3 vec = _t.P(knoop);
		List<Veld> list = new List<Veld>
		{
			new Veld("x", "x [mm]", Mm(vec.X)),
			new Veld("y", "y [mm]", Mm(vec.Y))
		};
		if (_t.Dim == 3)
		{
			list.Add(new Veld("z", "z [mm] (height)", Mm(vec.Z)));
		}
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Node " + knoop, list);
		if (dictionary == null)
		{
			return;
		}
		try
		{
			Vec3 p = new Vec3(InvoerVenster.Getal(dictionary["x"]) / 1000.0, InvoerVenster.Getal(dictionary["y"]) / 1000.0, (_t.Dim == 3) ? (InvoerVenster.Getal(dictionary["z"]) / 1000.0) : 0.0);
			Snapshot();
			_t.MoveNode(knoop, p);
			NaWijziging("Node " + knoop + " moved");
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter numbers.", "Node", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void DlgKnoopToevoegen()
	{
		List<Veld> list = new List<Veld>
		{
			new Veld("naam", "Name", _t.NewNodeName()),
			new Veld("x", "x [mm]", "0"),
			new Veld("y", "y [mm]", "0")
		};
		if (_t.Dim == 3)
		{
			list.Add(new Veld("z", "z [mm] (height)", "0"));
		}
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Add node", list);
		if (dictionary == null)
		{
			return;
		}
		try
		{
			string text = dictionary["naam"].Trim();
			if (text.Length == 0 || _t.HasNode(text))
			{
				throw new FormatException("name");
			}
			double x = InvoerVenster.Getal(dictionary["x"]) / 1000.0;
			double y = InvoerVenster.Getal(dictionary["y"]) / 1000.0;
			double z = ((_t.Dim == 3) ? (InvoerVenster.Getal(dictionary["z"]) / 1000.0) : 0.0);
			Snapshot();
			_t.AddNode(text, x, y, z);
			NaWijziging("Node " + text + " added");
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter a new (unique) name and numbers.", "Add node", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void DlgStaafToevoegen()
	{
		if (_t.NodeCount < 2)
		{
			_status.Text = "At least two nodes first";
			return;
		}
		string[] array = _t.NodeNames.ToArray();
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Add member", new Veld[2]
		{
			new Veld("a", "From node", array[0], array),
			new Veld("b", "To node", array[1], array)
		});
		if (dictionary != null)
		{
			Snapshot();
			if (_t.AddMember(dictionary["a"], dictionary["b"]))
			{
				NaWijziging($"Member {dictionary["a"]}-{dictionary["b"]} added");
			}
			else
			{
				_undo.RemoveAt(_undo.Count - 1);
				_status.Text = "That member already exists or has zero length";
			}
		}
	}

	private void VerwijderSelectie()
	{
		string selectedNode = _canvas.SelectedNode;
		if (selectedNode != null && _t.HasNode(selectedNode))
		{
			Snapshot();
			string text = (_canvas.Symmetry ? _canvas.MirrorOf(selectedNode) : null);
			_t.RemoveNode(selectedNode);
			if (text != null && text != selectedNode)
			{
				_t.RemoveNode(text);
			}
			_canvas.ClearSelection();
			NaWijziging("Node " + selectedNode + " deleted");
			return;
		}
		Member? selectedMember = _canvas.SelectedMember;
		if (!selectedMember.HasValue)
		{
			return;
		}
		Member valueOrDefault = selectedMember.GetValueOrDefault();
		Snapshot();
		if (_canvas.Symmetry)
		{
			string text2 = _canvas.MirrorOf(valueOrDefault.A);
			if (text2 != null)
			{
				string text3 = _canvas.MirrorOf(valueOrDefault.B);
				if (text3 != null)
				{
					selectedMember = _t.FindMember(text2, text3);
					if (selectedMember.HasValue)
					{
						Member valueOrDefault2 = selectedMember.GetValueOrDefault();
						if (valueOrDefault2 != valueOrDefault)
						{
							_t.RemoveMember(valueOrDefault2);
						}
					}
				}
			}
		}
		_t.RemoveMember(valueOrDefault);
		_canvas.ClearSelection();
		NaWijziging($"Member {valueOrDefault} deleted");
	}

	private void DlgTitel()
	{
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Title", new Veld[1]
		{
			new Veld("t", "Title of the model", _t.Title)
		});
		if (dictionary != null)
		{
			Snapshot();
			_t.Title = dictionary["t"];
			NaWijziging("Title changed");
		}
	}

	private void DlgGenerator()
	{
		DlgGenerator(null);
	}

	private void DlgGenerator(string? type)
	{
		bool flag = _t.Eisen != null;
		Dictionary<string, string> dictionary = InvoerVenster.Vraag(this, "Truss generator", new Veld[8]
		{
			new Veld("type", "Truss type", type ?? "Pratt", Generators.Types),
			new Veld("span", "Span [mm]", flag ? "1000" : "1200"),
			new Veld("h", "Height [mm]", "200"),
			new Veld("v", "Number of panels", "4"),
			new Veld("kg", "Total load [kg] (spread over the loaded nodes)", "70"),
			new Veld("x0", "Start at x [mm]", flag ? "100" : "0"),
			new Veld("y0", "Bottom chord at y [mm]", flag ? "960" : "0"),
			new Veld("eis", "Keep the project requirements of the current model", flag ? "yes" : "no", Veld.JaNee)
		}, "Generates a parametric truss. Warren, Modified Warren, Pratt, Howe and K-truss load the top chord; Fink loads the rafters; the arch takes one central load.");
		if (dictionary == null || !MagWeggooien())
		{
			return;
		}
		try
		{
			double num = InvoerVenster.Getal(dictionary["span"]) / 1000.0;
			double num2 = InvoerVenster.Getal(dictionary["h"]) / 1000.0;
			double num3 = InvoerVenster.Getal(dictionary["kg"]);
			int num4 = (int)InvoerVenster.Getal(dictionary["v"]);
			if (num4 < 1 || num <= 0.0 || num2 <= 0.0)
			{
				throw new FormatException();
			}
			Truss truss = Generators.Make(dictionary["type"], num, num2, num4, 1.0);
			double num5 = Math.Max(1, truss.Loads.Count);
			foreach (string item in truss.Loads.Keys.ToList())
			{
				truss.AddLoad(item, 0.0, (0.0 - num3) * 9.81 / 1000.0 / num5);
			}
			double x = InvoerVenster.Getal(dictionary["x0"]) / 1000.0;
			double y = InvoerVenster.Getal(dictionary["y0"]) / 1000.0;
			foreach (KeyValuePair<string, Vec3> item2 in truss.Nodes.ToList())
			{
				truss.MoveNode(item2.Key, item2.Value + new Vec3(x, y, 0.0));
			}
			if (dictionary["eis"] == "yes" && _t.Eisen != null)
			{
				truss.Eisen = _t.Eisen.Clone();
			}
			ZetModel(truss, null, dictionary["type"] + " generated");
			_gewijzigd = true;
			VerbergWelkom();
			Oplossen(stil: true);
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid numbers (panels at least 1).", "Truss generator", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void Sneltoetsen()
	{
		if (Lang.Dutch)
		{
			MessageBox.Show(this, "F5  oplossen                    F6  profielen optimaliseren\nF3  2D / 3D                     F  alles in beeld\nA  autostaven                   M  symmetrie aan / uit\nCtrl+N  nieuw    Ctrl+O  openen    Ctrl+S  opslaan\nCtrl+Z  ongedaan    Ctrl+Y  opnieuw\nDel  selectie verwijderen       Esc  stoppen / selecteren\nShift tijdens het tekenen van een staaf: stappen van 15°\n\nMuis: wieltje = zoomen rond de muis, rechter- of middelste knop slepen = schuiven.\n3D: links slepen = draaien, rechts = zoomen, midden = schuiven.", "Sneltoetsen", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		else
		{
			MessageBox.Show(this, "F5  solve                      F6  optimize profiles\nF3  2D / 3D                     F  fit all\nA  auto members                 M  symmetry on / off\nCtrl+N  new     Ctrl+O  open     Ctrl+S  save\nCtrl+Z  undo    Ctrl+Y  redo\nDel  delete selection           Esc  stop / select\nShift while drawing a member: 15° steps\n\nMouse: wheel = zoom around the mouse, right or middle button drag = pan.\n3D: left drag = rotate, right = zoom, middle = pan.", "Keyboard shortcuts", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
	}

	private void Over()
	{
		if (Lang.Dutch)
		{
			MessageBox.Show(this, $"{"Spantwerk"} {"4.2.0"}\n{Lang.T("Design, analyse and optimize trusses")}\n\n" + "Berekening: knopenmethode en stijfheidsmethode met de echte EA van elk profiel, eigen gewicht, veiligheids- en dynamische factor.\nStaaftoets (EN 1993-1-1 / -1-3, EN 1999-1-1): vloeien, netto doorsnede, knik, wringknik en buig-wringknik, plooien en excentriciteit in de knoop; bouten op afschuiving en stuik.\nOptimalisatie: lichtste profiel per staaf over staal en aluminium en de vormen strip, L, U, koker, 2L, 2U, binnen de beschikbare platen.\nBestanden: .vwp (uitwisselbaar met VakwerkFBD), STEP voor SolidWorks, rekenverslag, stuklijst en snijlijst.", "Over Spantwerk", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		else
		{
			MessageBox.Show(this, "Spantwerk 4.2.0\nDesign, analyse and optimize trusses\n\nAnalysis: method of joints and stiffness method with the real EA of every profile, self-weight, safety and dynamic factors.\nMember check (EN 1993-1-1 / -1-3, EN 1999-1-1): yielding, net section, flexural, torsional and flexural-torsional buckling, local plate buckling and joint eccentricity; bolts in shear and bearing.\nOptimizer: lightest profile per member over steel and aluminium and the shapes strip, L, U, box, 2L, 2U, within the available sheets.\nFiles: .vwp (compatible with VakwerkFBD), STEP for SolidWorks, calculation report, bill of materials and cutting list.", "About Spantwerk", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
	}
}
