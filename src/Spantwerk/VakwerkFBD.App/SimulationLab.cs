using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public class SimulationLab : Window
{
	private readonly Truss? _eigen;

	private readonly AnalysisSettings _as;

	private readonly OptimizerSettings _os;

	private readonly TrussCanvas2D _canvas = new TrussCanvas2D
	{
		ReadOnly = true,
		ColorBy = ColorMode.Utilisation
	};

	private readonly ComboBox _project = new ComboBox();

	private readonly ComboBox _vorm = new ComboBox();

	private readonly ComboBox _metaal = new ComboBox();

	private readonly ComboBox _kleur = new ComboBox();

	private readonly TextBox _kg = new TextBox
	{
		Text = "70"
	};

	private readonly TextBox _sf = new TextBox();

	private readonly TextBox _h = new TextBox
	{
		Text = "20"
	};

	private readonly TextBox _b = new TextBox
	{
		Text = "15"
	};

	private readonly TextBox _t = new TextBox();

	private readonly StackPanel _kaarten = new StackPanel();

	private readonly ListView _lijst;

	private readonly TextBlock _voortgang = new TextBlock
	{
		Foreground = Stijl.TekstZacht,
		TextWrapping = TextWrapping.Wrap,
		Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
	};

	private readonly ToggleButton _doorbuig;

	private readonly Image _doorsnede = new Image
	{
		Height = 70.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
	};

	private readonly List<Button> _knoppen = new List<Button>();

	private Truss _model = new Truss();

	private DesignResult? _d;

	private CancellationTokenSource? _stop;

	private static readonly string[] Vormen = new string[6] { "strip", "hoek", "U", "koker", "2L", "2U" };

	private const string Eigen = "Current model (from the editor)";

	private readonly ComboBox _diepte = new ComboBox();

	private readonly ComboBox _metalen = new ComboBox();

	private readonly ComboBox _dim = new ComboBox();

	private readonly CheckBox _live = new CheckBox
	{
		Content = "Show each design while it is tested",
		IsChecked = true,
		Margin = new Thickness(0.0, 4.0, 0.0, 2.0)
	};

	private readonly TextBlock _aantal = new TextBlock
	{
		Foreground = Stijl.TekstZacht,
		FontSize = 11.5,
		Margin = new Thickness(0.0, 0.0, 0.0, 4.0),
		TextWrapping = TextWrapping.Wrap
	};

	private readonly Border _genKaart = new Border
	{
		Visibility = Visibility.Collapsed
	};

	private readonly ProgressBar _bar = new ProgressBar
	{
		Height = 10.0,
		Minimum = 0.0,
		Maximum = 1.0,
		Margin = new Thickness(0.0, 6.0, 0.0, 6.0)
	};

	private readonly TextBlock _genTitel = new TextBlock
	{
		FontWeight = FontWeights.SemiBold,
		FontSize = 14.0
	};

	private readonly TextBlock _genTekst = new TextBlock
	{
		Foreground = Stijl.TekstZacht,
		TextWrapping = TextWrapping.Wrap
	};

	private readonly TextBlock _genBeste = new TextBlock
	{
		TextWrapping = TextWrapping.Wrap,
		Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
	};

	private readonly Canvas _grafiek = new Canvas
	{
		Height = 110.0,
		ClipToBounds = true,
		Background = Kleuren.B("#f7f9fc"),
		Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
	};

	private readonly DispatcherTimer _genKlok = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(250.0)
	};

	private readonly List<(int nr, double massa)> _punten = new List<(int, double)>();

	private readonly List<(int nr, double massa)> _besteLijn = new List<(int, double)>();

	private readonly List<GeneratedDesign> _geldig = new List<GeneratedDesign>();

	private GeneratorProgress? _laatste;

	private GeneratedDesign? _getoond;

	private bool _bezigGen;

	private int _telNr;

	private readonly View3D _view3d = new View3D
	{
		ColorBy = ColorMode.Utilisation,
		ShowEnvironment = true,
		StandaardMateriaal = Optimizer.Steel
	};

	private bool _was3D;

	private readonly Slider _torsie = new Slider
	{
		Minimum = 0.0,
		Maximum = 125.0,
		SmallChange = 5.0,
		LargeChange = 25.0,
		TickFrequency = 5.0,
		IsSnapToTickEnabled = true,
		Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
	};

	private readonly TextBlock _torsieTekst = new TextBlock
	{
		TextWrapping = TextWrapping.Wrap,
		FontSize = 11.5,
		Foreground = Stijl.TekstZacht
	};

	private readonly DispatcherTimer _torsieKlok = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(180.0)
	};

	private string _titel = "";

	private bool DrieD => _dim.SelectedIndex != 1;

	private int Niveau => Math.Max(0, _diepte.SelectedIndex) + 1;

	public event Action<Truss>? OpenInEditor;

	public SimulationLab(Window owner, string? project, Truss? eigen, AnalysisSettings a, OptimizerSettings o)
	{
		Owner = owner;
		_eigen = eigen;
		_as = a.Clone();
		_os = o.Clone();
		Title = "Simulation lab";
		Width = 1400.0;
		Height = 860.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Background = Stijl.Venster;
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 12.5;
		Icon = AppInfo.Icoon;
		Stijl.Toepassen(this);
		_sf.Text = InvoerVenster.Tekst(_as.SafetyFactor);
		_view3d.Joints = _as.Connections;
		_t.Text = InvoerVenster.Tekst(_os.Thickness);
		GridView gridView = new GridView();
		(string, string, double)[] array = new (string, string, double)[9]
		{
			("#", "Nr", 30.0),
			("Design", "Ontwerp", 170.0),
			("Profile", "Profiel", 110.0),
			("Metal", "Metaal", 66.0),
			("Mass", "Massa", 60.0),
			("Fails at", "Bezwijk", 64.0),
			("Eff.", "Efficientie", 48.0),
			("Util.", "Benut", 48.0),
			("Defl.", "Doorbuiging", 58.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (header, path, width) = array[i];
			gridView.Columns.Add(new GridViewColumn
			{
				Header = header,
				DisplayMemberBinding = new Binding(path),
				Width = width
			});
		}
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(TextBlock));
		frameworkElementFactory.SetBinding(TextBlock.TextProperty, new Binding("Oordeel"));
		frameworkElementFactory.SetBinding(TextBlock.ForegroundProperty, new Binding("Kleur"));
		frameworkElementFactory.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
		gridView.Columns.Add(new GridViewColumn
		{
			Header = "Verdict",
			Width = 54.0,
			CellTemplate = new DataTemplate
			{
				VisualTree = frameworkElementFactory
			}
		});
		_lijst = new ListView
		{
			View = gridView,
			BorderThickness = new Thickness(0.0)
		};
		_lijst.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			if (_lijst.SelectedItem is SimRij { Model: not null } simRij)
			{
				Toon(simRij.Model.Clone(), simRij.Ontwerp);
			}
		};
		_doorbuig = Stijl.Schakel("\ue8ad", "Show deflection", "Deformed shape (exaggerated)", () =>
		{
			TrussCanvas2D canvas = _canvas;
			bool showDeformed = (_view3d.ShowDeformed = _doorbuig.IsChecked == true);
			canvas.ShowDeformed = showDeformed;
			_canvas.InvalidateVisual();
			Ververs3D();
		}, groot: false);
		Grid grid = new Grid
		{
			Margin = new Thickness(8.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(300.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(560.0)
		});
		Border element = new Border
		{
			Child = new ScrollViewer
			{
				Content = MaakBediening(),
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			},
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0)
		};
		grid.Children.Add(element);
		Grid grid2 = new Grid
		{
			Children = { (UIElement)_canvas }
		};
		_view3d.Root.Visibility = Visibility.Collapsed;
		grid2.Children.Add(_view3d.Root);
		Border element2 = new Border
		{
			Child = grid2,
			Margin = new Thickness(8.0, 0.0, 8.0, 0.0),
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0),
			ClipToBounds = true
		};
		Grid.SetColumn(element2, 1);
		grid.Children.Add(element2);
		DockPanel dockPanel = new DockPanel();
		DockPanel.SetDock(_genKaart, Dock.Top);
		dockPanel.Children.Add(_genKaart);
		DockPanel.SetDock(_kaarten, Dock.Top);
		dockPanel.Children.Add(_kaarten);
		TextBlock element3 = new TextBlock
		{
			Text = "Comparison  (click a row to show it)",
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(2.0, 6.0, 2.0, 4.0)
		};
		DockPanel.SetDock(element3, Dock.Top);
		dockPanel.Children.Add(element3);
		dockPanel.Children.Add(new Border
		{
			Child = _lijst,
			Background = Stijl.Paneel,
			BorderBrush = Stijl.Rand,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(8.0),
			ClipToBounds = true
		});
		Grid.SetColumn(dockPanel, 2);
		grid.Children.Add(dockPanel);
		Content = grid;
		List<string> list = Requirements.ProjectNames.ToList();
		if (_eigen != null)
		{
			list.Add("Current model (from the editor)");
		}
		_project.ItemsSource = list;
		_project.SelectedItem = ((project != null && list.Contains(project)) ? project : list[0]);
		_project.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			LaadProject();
		};
		Loaded += (object _, RoutedEventArgs _) =>
		{
			LaadProject();
		};
		Closed += (object? _, EventArgs _) =>
		{
			_stop?.Cancel();
			_genKlok.Stop();
		};
		_genKlok.Tick += (object? _, EventArgs _) =>
		{
			GenVernieuw(einde: false);
		};
		MaakGenKaart();
	}

	private void MaakGenKaart()
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(_genTitel);
		stackPanel.Children.Add(_bar);
		stackPanel.Children.Add(_genTekst);
		stackPanel.Children.Add(_genBeste);
		stackPanel.Children.Add(_grafiek);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "dots = designs that carry the load (own mass), line = lightest so far",
			FontSize = 10.5,
			Foreground = Stijl.TekstZacht
		});
		_genKaart.Child = Stijl.Kaart(stackPanel);
		_grafiek.SizeChanged += (object _, SizeChangedEventArgs _) =>
		{
			TekenGrafiek();
		};
	}

	private OptimizerSettings GenInstellingen()
	{
		OptimizerSettings optimizerSettings = _os.Clone();
		optimizerSettings.UseSteel = _metalen.SelectedIndex != 2;
		optimizerSettings.UseAluminium = _metalen.SelectedIndex != 1;
		return optimizerSettings;
	}

	private async void TelOntwerpen()
	{
		string naam = (_project.SelectedItem as string) ?? "KUBO";
		if (naam == "Current model (from the editor)")
		{
			_aantal.Text = "Choose KUBO, Octatube or Mammoet to generate designs.";
			return;
		}
		int nr = ++_telNr;
		int niveau = Niveau;
		bool drie = DrieD;
		int combis = Optimizer.ThicknessCombos(GenInstellingen()).Count;
		_aantal.Text = "Counting layouts ...";
		try
		{
			int value = await Task.Run(() => DesignGenerator.Layouts(Requirements.Default(naam), niveau, drie).Count);
			if (nr == _telNr)
			{
				_aantal.Text = $"{value} layouts fit the build space; each is optimized for {combis} sheet thickness combination(s)." + (drie ? " 3D: two truss planes on the 250 × 250 mm bolt square, bolted supports, purlins and bracing outside the free space." : "");
			}
		}
		catch (Exception)
		{
			if (nr == _telNr)
			{
				_aantal.Text = "";
			}
		}
	}

	private async void Genereer()
	{
		if (_bezigGen || !LeesInstellingen())
		{
			return;
		}
		string naam = (_project.SelectedItem as string) ?? "KUBO";
		if (naam == "Current model (from the editor)")
		{
			MessageBox.Show(this, Lang.T("The design generator works for the KUBO, Octatube and Mammoet projects."), Title, MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		Requirements e = Requirements.Default(naam);
		e.Massa = InvoerVenster.Getal(_kg.Text);
		AnalysisSettings a = _as.Clone();
		OptimizerSettings o = GenInstellingen();
		int niveau = Niveau;
		bool drie = DrieD;
		double torsie = _torsie.Value;
		_stop = new CancellationTokenSource();
		CancellationToken ct = _stop.Token;
		_punten.Clear();
		_besteLijn.Clear();
		_geldig.Clear();
		_laatste = null;
		_getoond = null;
		_bezigGen = true;
		_genKaart.Visibility = Visibility.Visible;
		_genTitel.Text = $"Generating {naam} designs{(drie ? " in 3D" : "")} ...";
		_genTekst.Text = "Building the layouts ...";
		_genBeste.Text = "";
		_bar.Value = 0.0;
		_lijst.ItemsSource = null;
		Bezig(aan: true);
		_genKlok.Start();
		Progress<GeneratorProgress> voortgang = new Progress<GeneratorProgress>((GeneratorProgress p) =>
		{
			if ((object)_laatste == null || p.Done >= _laatste.Done)
			{
				_laatste = p;
			}
			if (p.Latest.Valid)
			{
				_geldig.Add(p.Latest);
				_punten.Add((p.Done, p.Latest.Mass));
			}
			if (p.NewBest && (object)p.Best != null)
			{
				_besteLijn.Add((p.Done, p.Best.Mass));
			}
		});
		List<GeneratedDesign> res;
		try
		{
			res = await Task.Run(() => DesignGenerator.Run(e, Optimizer.Steel, a, o, niveau, ct, voortgang, drie, drie ? torsie : 0.0));
		}
		catch (Exception ex) when ((ex is InvalidOperationException || ex is OperationCanceledException) ? true : false)
		{
			res = _geldig.OrderBy((GeneratedDesign x) => x.Mass).ToList();
		}
		await Task.Delay(300);
		_genKlok.Stop();
		_bezigGen = false;
		bool isCancellationRequested = ct.IsCancellationRequested;
		Bezig(aan: false);
		GenVernieuw(einde: true);
		_genTitel.Text = (isCancellationRequested ? $"Stopped: {res.Count} {naam} designs carry the load" : $"Done: {res.Count} {naam} designs carry the load");
		if (res.Count > 0)
		{
			Toon(res[0].Model.Clone(), $"Lightest generated design: {res[0].Pattern}, {res[0].Shape} · {res[0].Description}");
		}
	}

	private void GenVernieuw(bool einde)
	{
		GeneratorProgress laatste = _laatste;
		if ((object)laatste == null)
		{
			return;
		}
		_bar.Value = ((laatste.Total == 0) ? 0.0 : ((double)laatste.Done / (double)laatste.Total));
		_genTekst.Text = $"{laatste.Done} / {laatste.Total} designs tested  ·  {laatste.Valid} carry the load  ·  {T(laatste.Elapsed)} elapsed" + ((einde || laatste.Done >= laatste.Total) ? "" : ("  ·  about " + T(laatste.Remaining) + " left")) + $"  ·  {Environment.ProcessorCount} cores";
		GeneratedDesign best = laatste.Best;
		if ((object)best != null)
		{
			DesignResult design = best.Design;
			if (design != null)
			{
				double num = design.Members.Where((MemberEval m) =>
				{
					Materiaal material = m.Material;
					return material != null && !material.IsAlu;
				}).Sum((MemberEval m) => m.Mass);
				double num2 = design.Members.Where((MemberEval m) => m.Material?.IsAlu ?? false).Sum((MemberEval m) => m.Mass);
				_genBeste.Text = $"Lightest so far: {design.TotalMass * 1000.0:0} g  (steel {num * 1000.0:0} g, aluminium {num2 * 1000.0:0} g, joints {design.ConnectionMass * 1000.0:0} g)  ·  fails at {design.FailureLoadKg:0} kg  ·  efficiency {design.Efficiency:0}×  ·  {best.Pattern}, {best.Shape}, {best.Description}" + ((best.Result.SteelThickness > 0.0 || best.Result.AluThickness > 0.0) ? ("  ·  sheets: " + Dikte(best.Result)) : "");
				goto IL_03a7;
			}
		}
		_genBeste.Text = ((laatste.Done > 0) ? "No design carries the load yet ..." : "");
		goto IL_03a7;
		IL_03a7:
		List<GeneratedDesign> source = _geldig.OrderBy((GeneratedDesign x) => x.Mass).Take(30).ToList();
		int nr = 1;
		_lijst.ItemsSource = source.Select((GeneratedDesign g) => RijVan(nr++, $"{g.Pattern}, {g.Shape} · {g.Description}", g.Model, g.Design, Dikte(g.Result))).ToList();
		GeneratedDesign generatedDesign;
		if (einde)
		{
			generatedDesign = laatste.Best;
		}
		else
		{
			generatedDesign = ((_live.IsChecked == true) ? laatste.Latest : laatste.Best);
		}
		if ((object)generatedDesign != null && generatedDesign != _getoond && generatedDesign.Design != null)
		{
			_getoond = generatedDesign;
			ToonSnel(generatedDesign, (generatedDesign == laatste.Best) ? "Lightest so far" : $"Testing design {generatedDesign.Index}");
		}
		TekenGrafiek();
		static string T(TimeSpan t)
		{
			if (!(t.TotalHours >= 1.0))
			{
				return t.ToString("m\\:ss");
			}
			return t.ToString("h\\:mm\\:ss");
		}
	}

	private static string Dikte(OptimizerResult r)
	{
		return string.Join(" / ", new string[2]
		{
			(r.SteelThickness > 0.0) ? $"steel {r.SteelThickness:0.#}" : null,
			(r.AluThickness > 0.0) ? $"alu {r.AluThickness:0.#}" : null
		}.Where((string x) => x != null)) + " mm";
	}

	private void ToonSnel(GeneratedDesign g, string kop)
	{
		bool num = _canvas.Truss.NodeCount == 0 || _canvas.Truss.Eisen?.Project != g.Model.Eisen?.Project;
		_model = g.Model;
		_canvas.Truss = g.Model;
		_canvas.Labels = Naming.MemberLabels(g.Model);
		_d = g.Design;
		_canvas.Result = _d?.Result;
		_canvas.Design = _d;
		if (num && g.Model.Dim == 2)
		{
			_canvas.FitView();
		}
		_canvas.InvalidateVisual();
		Zet3D(g.Model, zoom: false);
		Kaarten($"{kop}: {g.Pattern}, {g.Shape} · {g.Description}" + (g.Valid ? "" : "  (does not carry the load)"));
	}

	private void TekenGrafiek()
	{
		_grafiek.Children.Clear();
		double W = _grafiek.ActualWidth;
		double H = _grafiek.ActualHeight;
		GeneratorProgress p = _laatste;
		if (W < 20.0 || H < 20.0 || (object)p == null || p.Total == 0 || _punten.Count == 0)
		{
			return;
		}
		double lo = _punten.Min(((int nr, double massa) x) => x.massa);
		double hi = Math.Min(_punten.Max(((int nr, double massa) x) => x.massa), lo * 3.0);
		if (hi - lo < 1E-09)
		{
			hi = lo * 1.1 + 1E-06;
		}
		GeometryGroup geometryGroup = new GeometryGroup();
		foreach (var (nr, m) in _punten)
		{
			geometryGroup.Children.Add(new EllipseGeometry(new Point(X(nr), Y(m)), 1.8, 1.8));
		}
		geometryGroup.Freeze();
		_grafiek.Children.Add(new Path
		{
			Data = geometryGroup,
			Fill = Kleuren.B("#8aa4c8", 0.75)
		});
		Polyline polyline = new Polyline
		{
			Stroke = Stijl.Accent,
			StrokeThickness = 2.0
		};
		double? num = null;
		foreach (var (nr2, num2) in _besteLijn)
		{
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				polyline.Points.Add(new Point(X(nr2), Y(valueOrDefault)));
			}
			polyline.Points.Add(new Point(X(nr2), Y(num2)));
			num = num2;
		}
		if (num.HasValue)
		{
			double valueOrDefault2 = num.GetValueOrDefault();
			polyline.Points.Add(new Point(X(p.Done), Y(valueOrDefault2)));
		}
		_grafiek.Children.Add(polyline);
		Label($"{hi * 1000.0:0} g", 4.0, 0.0);
		Label($"{lo * 1000.0:0} g", 4.0, H - 22.0);
		Label($"{p.Done} / {p.Total}", W - 70.0, H - 16.0);
		void Label(string t, double x, double y)
		{
			TextBlock element = new TextBlock
			{
				Text = t,
				FontSize = 10.0,
				Foreground = Stijl.TekstZacht
			};
			Canvas.SetLeft(element, x);
			Canvas.SetTop(element, y);
			_grafiek.Children.Add(element);
		}
		double X(int num3)
		{
			return 6.0 + (W - 12.0) * (double)num3 / (double)p.Total;
		}
		double Y(double val)
		{
			return H - 8.0 - (H - 22.0) * (Math.Min(val, hi) - lo) / (hi - lo);
		}
	}

	private UIElement MaakBediening()
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(14.0, 12.0, 14.0, 12.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Simulation lab",
			FontSize = 18.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(Stijl.Zacht("Test a project truss with different profiles and metals, or let the lab search all layouts for the lightest design."));
		stackPanel.Children.Add(Stijl.Sectie("Set-up"));
		stackPanel.Children.Add(Rij("Truss", _project));
		stackPanel.Children.Add(Rij("Test load [kg]", _kg));
		stackPanel.Children.Add(Rij("Safety factor", _sf));
		stackPanel.Children.Add(MaakTorsie());
		stackPanel.Children.Add(Stijl.Sectie("Test one profile for all members"));
		_vorm.ItemsSource = Vormen.Select(Tr.ShapeLong).ToList();
		_vorm.SelectedIndex = 2;
		_metaal.ItemsSource = new string[2] { "Steel (DC01)", "Aluminium (1050A)" };
		_metaal.SelectedIndex = 0;
		stackPanel.Children.Add(Rij("Shape", _vorm));
		stackPanel.Children.Add(Rij("Metal", _metaal));
		stackPanel.Children.Add(Rij("h / width [mm]", _h));
		stackPanel.Children.Add(Rij("flange b [mm]", _b));
		stackPanel.Children.Add(Rij("t [mm]", _t));
		Control[] array = new Control[2] { _vorm, _metaal };
		for (int i = 0; i < array.Length; i++)
		{
			((Selector)array[i]).SelectionChanged += (object _, SelectionChangedEventArgs _) =>
			{
				Voorbeeld();
			};
		}
		TextBox[] array2 = new TextBox[3] { _h, _b, _t };
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i].TextChanged += (object _, TextChangedEventArgs _) =>
			{
				Voorbeeld();
			};
		}
		stackPanel.Children.Add(_doorsnede);
		stackPanel.Children.Add(Knop("\ue768", "Run test", "Load the truss with this profile everywhere", TestUniform, accent: true));
		stackPanel.Children.Add(Knop("\ue80a", "Compare all profiles", "Per shape and metal: the lightest size that holds (all members the same)", Vergelijk));
		stackPanel.Children.Add(Stijl.Sectie("Generate designs"));
		stackPanel.Children.Add(Stijl.Zacht("Builds many different trusses for the project (Pratt, Howe, Warren, X-braced; flat, gable, arch; spans, heights, panels), gives each the lightest profiles and ranks the ones that carry the load by their own mass."));
		_diepte.ItemsSource = new string[3] { "Quick", "Normal", "Thorough" };
		_diepte.SelectedIndex = 1;
		_diepte.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			TelOntwerpen();
		};
		_metalen.ItemsSource = new string[3] { "Steel + aluminium", "Steel only", "Aluminium only" };
		_metalen.SelectedIndex = 0;
		_dim.ItemsSource = new string[2] { "3D (two planes + bracing)", "2D (one truss plane)" };
		_dim.SelectedIndex = 0;
		_dim.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			TelOntwerpen();
		};
		stackPanel.Children.Add(Rij("Model", _dim));
		stackPanel.Children.Add(Rij("Search depth", _diepte));
		stackPanel.Children.Add(Rij("Metals", _metalen));
		stackPanel.Children.Add(_live);
		stackPanel.Children.Add(_aantal);
		stackPanel.Children.Add(Knop("\ue8fd", "Generate designs", "Generate, optimize and rank many trusses on all processor cores", Genereer, accent: true));
		Button element = Stijl.Knop("\ue711", "Stop", "Stop generating (the designs found so far are kept)", () =>
		{
			_stop?.Cancel();
		}, groot: false);
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(Stijl.Sectie("Optimize"));
		stackPanel.Children.Add(Knop("\ue945", "Optimize per member", "Every member its own lightest profile (steel or aluminium)", Optimaliseer, accent: true));
		stackPanel.Children.Add(Knop("\ue721", "Search all layouts", "All spans, heights, panels and legs of the project family, optimized on all processor cores", Zoek));
		Button element2 = Stijl.Knop("\ue711", "Stop search", "Stop the running search", () =>
		{
			_stop?.Cancel();
		}, groot: false);
		stackPanel.Children.Add(element2);
		stackPanel.Children.Add(_voortgang);
		stackPanel.Children.Add(Stijl.Sectie("View"));
		_kleur.ItemsSource = new string[4] { "Utilisation", "Force", "Material", "Plain" };
		_kleur.SelectedIndex = 0;
		_kleur.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			if (Enum.TryParse<ColorMode>(_kleur.SelectedItem as string, out var result))
			{
				TrussCanvas2D canvas = _canvas;
				ColorMode colorBy = (_view3d.ColorBy = result);
				canvas.ColorBy = colorBy;
				_canvas.InvalidateVisual();
				Ververs3D();
			}
		};
		stackPanel.Children.Add(Rij("Colour by", _kleur));
		stackPanel.Children.Add(_doorbuig);
		CheckBox bouten = new CheckBox
		{
			Content = "Bolts & gusset plates in 3D",
			IsChecked = true,
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		bouten.Click += (object _, RoutedEventArgs _) =>
		{
			_view3d.ShowJoints = bouten.IsChecked == true;
			Ververs3D();
		};
		stackPanel.Children.Add(bouten);
		stackPanel.Children.Add(Stijl.Sectie("Use the result"));
		stackPanel.Children.Add(Knop("\ue72d", "Open in the editor", "Continue with this design in the main window", () =>
		{
			OpenInEditor?.Invoke(_model.Clone());
		}, accent: false, groot: true));
		Voorbeeld();
		return stackPanel;
	}

	private static UIElement Rij(string label, Control c)
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 2.0, 0.0, 2.0),
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(104.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				}
			},
			Children = { (UIElement)new TextBlock
			{
				Text = label,
				Foreground = Stijl.TekstZacht,
				VerticalAlignment = VerticalAlignment.Center
			} }
		};
		Grid.SetColumn(c, 1);
		grid.Children.Add(c);
		return grid;
	}

	private Button Knop(string glyph, string tekst, string tip, Action a, bool accent = false, bool groot = false)
	{
		Button button = Stijl.Knop(glyph, tekst, tip, a, groot: false, accent);
		button.Margin = new Thickness(0.0, 3.0, 0.0, 3.0);
		button.HorizontalAlignment = HorizontalAlignment.Stretch;
		button.Padding = new Thickness(10.0, 6.0, 10.0, 6.0);
		_knoppen.Add(button);
		return button;
	}

	private void Bezig(bool aan, string tekst = "")
	{
		foreach (Button item in _knoppen)
		{
			item.IsEnabled = !aan;
		}
		Cursor = (aan ? Cursors.AppStarting : null);
		_voortgang.Text = tekst;
	}

	private void Voorbeeld()
	{
		string text = Vormen[Math.Max(0, _vorm.SelectedIndex)];
		TextBox b = _b;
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
		b.IsEnabled = isEnabled;
		try
		{
			_doorsnede.Source = Doorsnedebeeld.Maak(text, InvoerVenster.Getal(_h.Text), InvoerVenster.Getal(_b.Text), InvoerVenster.Getal(_t.Text), _metaal.SelectedIndex == 1);
		}
		catch (FormatException)
		{
			_doorsnede.Source = null;
		}
	}

	private bool LeesInstellingen()
	{
		try
		{
			_as.SafetyFactor = Math.Max(1.0, InvoerVenster.Getal(_sf.Text));
			_os.Thickness = InvoerVenster.Getal(_t.Text);
			ZetLast(InvoerVenster.Getal(_kg.Text));
			return true;
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid numbers.", Title, MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return false;
		}
	}

	private void ZetLast(double kg)
	{
		double num = _model.Loads.Values.Sum((Vec3 v) => v.Length);
		if (num < 1E-12)
		{
			return;
		}
		double num2 = kg * 9.81 / 1000.0 / num;
		foreach (string item in _model.Loads.Keys.ToList())
		{
			_model.Loads[item] = _model.Loads[item] * num2;
		}
	}

	private static Truss Basis(string naam, Truss? eigen)
	{
		if (naam == "Current model (from the editor)" && eigen != null)
		{
			return eigen.Clone();
		}
		Truss truss = Templates.Project(naam);
		truss.RenameNodes(Naming.LogicalNodeNames(truss));
		return truss;
	}

	private void LaadProject()
	{
		string text = (_project.SelectedItem as string) ?? "KUBO";
		_model = Basis(text, _eigen);
		TrussCanvas2D canvas = _canvas;
		View3D view3d = _view3d;
		Backdrop backdrop = (view3d.Backdrop = text switch
		{
			"KUBO" => Backdrop.Greenhouse, 
			"Octatube" => Backdrop.Sky, 
			"Mammoet" => Backdrop.Quay, 
			_ => Backdrop.Workshop, 
		});
		canvas.Backdrop = backdrop;
		_lijst.ItemsSource = null;
		Toon(_model, text);
		_canvas.FitView();
		if (_model.Loads.Count > 0)
		{
			_kg.Text = (_model.Loads.Values.Sum((Vec3 v) => v.Length) * 1000.0 / 9.81).ToString("0.#", CultureInfo.InvariantCulture);
		}
		TelOntwerpen();
	}

	private void Toon(Truss t, string titel)
	{
		_titel = titel;
		if (t.Dim == 3 && Torsion.Possible(t))
		{
			t = Torsion.Apply(t, _torsie.Value);
		}
		if (t.Dim == 3 && _torsie.Value > 0.0)
		{
			titel += $"  ·  torsion e = {_torsie.Value:0} mm (M = {Torsion.Moment(t, _torsie.Value):0.0} N·m)";
		}
		_model = t;
		TorsieTekst();
		_canvas.Truss = t;
		_canvas.Labels = Naming.MemberLabels(t);
		_d = null;
		try
		{
			_d = DesignCheck.Run(t, Optimizer.Steel, _as);
		}
		catch (InvalidOperationException)
		{
		}
		_canvas.Result = _d?.Result;
		_canvas.Design = _d;
		_canvas.InvalidateVisual();
		Zet3D(t, zoom: true);
		Kaarten(titel);
	}

	private void Zet3D(Truss t, bool zoom)
	{
		bool flag = t.Dim == 3;
		_canvas.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		_view3d.Root.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (!flag)
		{
			_was3D = false;
			return;
		}
		_view3d.Design = _d;
		_view3d.Toon(t, _d?.Result, zoom || !_was3D);
		_was3D = true;
	}

	private void Ververs3D()
	{
		if (_model.Dim == 3)
		{
			Zet3D(_model, zoom: false);
		}
	}

	private UIElement MaakTorsie()
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 2.0)
		};
		DockPanel dockPanel = new DockPanel();
		TextBlock waarde = new TextBlock
		{
			FontWeight = FontWeights.SemiBold,
			Foreground = Stijl.Accent
		};
		DockPanel.SetDock(waarde, Dock.Right);
		dockPanel.Children.Add(waarde);
		dockPanel.Children.Add(new TextBlock
		{
			Text = "Torsion (load off-centre)",
			Foreground = Stijl.TekstZacht
		});
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(_torsie);
		stackPanel.Children.Add(_torsieTekst);
		_torsie.ToolTip = "Shifts the test load sideways between the two truss planes. The structure is twisted by M = F × e; the bracing between the planes has to carry it. 0 = centred static load.";
		_torsie.ValueChanged += (object _, RoutedPropertyChangedEventArgs<double> _) =>
		{
			waarde.Text = $"e = {_torsie.Value:0} mm";
			TorsieTekst();
			_torsieKlok.Stop();
			_torsieKlok.Start();
		};
		_torsieKlok.Tick += (object? _, EventArgs _) =>
		{
			_torsieKlok.Stop();
			if (!_bezigGen && _model.Dim == 3)
			{
				Toon(Torsion.Apply(_model, _torsie.Value), _titel);
			}
		};
		waarde.Text = "e = 0 mm";
		TorsieTekst();
		return stackPanel;
	}

	private void TorsieTekst()
	{
		double value = _torsie.Value;
		if (_model.Dim != 3)
		{
			_torsieTekst.Text = "Works on 3D designs (two truss planes): generate in 3D or open a 3D design. The generator then optimizes every design for this twist.";
			return;
		}
		double value2 = _model.Loads.Values.Sum((Vec3 v) => v.Length) * 1000.0 / 9.81;
		_torsieTekst.Text = ((value <= 0.0) ? "Centred load: no twist (the static test case)." : $"Twisting moment M = {Torsion.Moment(_model, value):0.0} N·m ({value2:0} kg × {value:0} mm). The generator and the optimizer design for it; the shown design is re-checked live.");
	}

	private void Kaarten(string titel)
	{
		_kaarten.Children.Clear();
		_kaarten.Children.Add(new TextBlock
		{
			Text = titel,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 2.0, 6.0)
		});
		DesignResult d = _d;
		if (d == null || !d.AllProfiles)
		{
			_kaarten.Children.Add(Stijl.Kaart(Stijl.Zacht((d == null) ? "This truss cannot be analysed (mechanism)." : "No profiles yet: run a test with one profile, compare all profiles, or optimize per member.")));
			return;
		}
		bool flag = d.Ok && d.FailureLoadKg >= d.AppliedLoadKg * _as.SafetyFactor - 1E-06;
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3
		};
		uniformGrid.Children.Add(Kaart("Verdict", flag ? "PASS" : "FAIL", flag ? $"holds {d.AppliedLoadKg:0} kg × SF {_as.SafetyFactor:0.##}" : "overloaded, too slender or too flexible", flag ? Stijl.Goed : Stijl.Fout));
		uniformGrid.Children.Add(Kaart("Structure mass", (d.TotalMass < 10.0) ? $"{d.TotalMass * 1000.0:0} g" : $"{d.TotalMass:0.0} kg", $"joints {d.ConnectionMass * 1000.0:0} g", Kleuren.Tekst));
		uniformGrid.Children.Add(Kaart("Efficiency", $"{d.Efficiency:0}×", "failure load / own weight", Stijl.Accent));
		uniformGrid.Children.Add(Kaart("Fails at", double.IsInfinity(d.FailureLoadKg) ? "-" : $"{d.FailureLoadKg:0} kg", ((object)d.FirstToFail == null) ? "" : (d.FirstToFail.Label + ": " + Tr.Governing(d.FirstToFail.Governing)), Kleuren.Tekst));
		UIElementCollection children = uniformGrid.Children;
		string waarde = $"{d.MaxUtil * 100.0:0} %";
		string sub = d.Critical?.Label ?? "";
		Brush kleur;
		if (d.MaxUtil > 1.0)
		{
			kleur = Stijl.Fout;
		}
		else
		{
			kleur = ((d.MaxUtil > 0.85) ? Stijl.Let : Stijl.Goed);
		}
		children.Add(Kaart("Highest utilisation", waarde, sub, kleur));
		uniformGrid.Children.Add(Kaart("Deflection", $"{d.LoadPointDeflectionMm:0.00} mm", $"limit {_as.MaxDeflectionMm:0} mm", d.DeflectionOk ? Stijl.Goed : Stijl.Fout));
		_kaarten.Children.Add(uniformGrid);
	}

	private static UIElement Kaart(string titel, string waarde, string sub, Brush kleur)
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
		return border;
	}

	private SimRij RijVan(int nr, string ontwerp, Truss t, DesignResult d, string? profiel = null, string? metaal = null)
	{
		bool flag = d.Ok && d.FailureLoadKg >= d.AppliedLoadKg * _as.SafetyFactor - 1E-06;
		List<bool> list = (from m in d.Members
			where m.Material != null
			select m.Material.IsAlu).Distinct().ToList();
		return new SimRij(nr.ToString(), ontwerp, profiel ?? $"{(from m in d.Members
			where m.Profile != null
			select m.Profile.Naam).Distinct().Count()} profiles", metaal ?? ((list.Count == 2) ? "mixed" : (list.FirstOrDefault() ? "Alu" : "Steel")), $"{d.TotalMass * 1000.0:0} g", double.IsInfinity(d.FailureLoadKg) ? "-" : $"{d.FailureLoadKg:0} kg", $"{d.Efficiency:0}×", $"{d.MaxUtil * 100.0:0}%", $"{d.LoadPointDeflectionMm:0.0} mm", flag ? "PASS" : "FAIL", flag ? Stijl.Goed : Stijl.Fout)
		{
			Model = t.Clone()
		};
	}

	private void TestUniform()
	{
		if (!LeesInstellingen())
		{
			return;
		}
		try
		{
			string text = Vormen[Math.Max(0, _vorm.SelectedIndex)];
			double num = InvoerVenster.Getal(_h.Text);
			double num2 = InvoerVenster.Getal(_b.Text);
			double num3 = InvoerVenster.Getal(_t.Text);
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
			Profiel profiel = Profielen.Maak(vorm, h, flag ? num : num2, num3, (_metaal.SelectedIndex == 1) ? Optimizer.Aluminium : Optimizer.Steel);
			Truss truss = _model.Clone();
			truss.Profiles.Clear();
			foreach (Member member in truss.Members)
			{
				truss.Profiles[member] = profiel.Naam;
			}
			Toon(truss, $"{_project.SelectedItem}: {Tr.Profile(profiel.Naam)} for every member");
			if (_d != null && _d.AllProfiles)
			{
				IEnumerable<SimRij> obj = _lijst.ItemsSource as IEnumerable<SimRij>;
				List<SimRij> list = ((obj != null) ? obj.ToList() : null) ?? new List<SimRij>();
				list.Insert(0, RijVan(list.Count + 1, "Uniform test", truss, _d, Tr.ProfileShort(profiel), (_metaal.SelectedIndex == 1) ? "Alu" : "Steel"));
				_lijst.ItemsSource = list;
			}
		}
		catch (FormatException)
		{
			Dlg.Show(this, "Enter valid sizes: h larger than 2 × t.", Title, MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private async void Vergelijk()
	{
		if (!LeesInstellingen())
		{
			return;
		}
		Truss basis = _model.Clone();
		basis.Profiles.Clear();
		AnalysisSettings a = _as.Clone();
		OptimizerSettings o = _os.Clone();
		Bezig(aan: true, "Comparing profiles ...");
		List<(string, bool, Truss, DesignResult, Profiel)> list = await Task.Run(() =>
		{
			List<(string, bool, Truss, DesignResult, Profiel)> list2 = new List<(string, bool, Truss, DesignResult, Profiel)>();
			string[] vormen = Vormen;
			foreach (string text in vormen)
			{
				bool[] array = new bool[2] { false, true };
				foreach (bool flag in array)
				{
					OptimizerSettings optimizerSettings = o.Clone();
					optimizerSettings.Shapes = new HashSet<string> { text };
					optimizerSettings.UseSteel = !flag;
					optimizerSettings.UseAluminium = flag;
					foreach (Candidate item in Optimizer.Candidates(optimizerSettings))
					{
						Truss truss = basis.Clone();
						foreach (Member member in truss.Members)
						{
							truss.Profiles[member] = item.Profile.Naam;
						}
						DesignResult designResult;
						try
						{
							designResult = DesignCheck.Run(truss, Optimizer.Steel, a);
						}
						catch (InvalidOperationException)
						{
							break;
						}
						if (designResult.StrengthOk && designResult.DeflectionOk)
						{
							list2.Add((text, flag, truss, designResult, item.Profile));
							break;
						}
					}
				}
			}
			return list2.OrderBy(((string vorm, bool alu, Truss t, DesignResult d, Profiel p) x) => x.d.TotalMass).ToList();
		});
		Bezig(aan: false, (list.Count == 0) ? "No uniform profile is strong enough in the allowed size range." : $"{list.Count} shape/metal combinations hold the load; lightest first.");
		_lijst.ItemsSource = list.Select(((string vorm, bool alu, Truss t, DesignResult d, Profiel p) x, int i) => RijVan(i + 1, Tr.ShapeLong(x.vorm), x.t, x.d, Tr.ProfileShort(x.p), x.alu ? "Alu" : "Steel")).ToList();
		if (list.Count > 0)
		{
			Toon(list[0].Item3.Clone(), "Lightest uniform profile: " + Tr.Profile(list[0].Item5.Naam));
		}
	}

	private async void Optimaliseer()
	{
		if (!LeesInstellingen())
		{
			return;
		}
		Truss basis = _model.Clone();
		AnalysisSettings a = _as.Clone();
		OptimizerSettings o = _os.Clone();
		Bezig(aan: true, "Optimizing ...");
		OptimizerResult optimizerResult;
		try
		{
			optimizerResult = await Task.Run(() => Optimizer.Run(basis, Optimizer.Steel, a, o));
		}
		catch (InvalidOperationException ex)
		{
			Bezig(aan: false, ex.Message);
			return;
		}
		Bezig(aan: false, string.Join(" ", optimizerResult.Log));
		Toon(optimizerResult.Model, $"{_project.SelectedItem}: optimized per member");
		if (_d != null && _d.AllProfiles)
		{
			IEnumerable<SimRij> obj = _lijst.ItemsSource as IEnumerable<SimRij>;
			List<SimRij> list = ((obj != null) ? obj.ToList() : null) ?? new List<SimRij>();
			list.Insert(0, RijVan(list.Count + 1, "Optimized per member", optimizerResult.Model, _d));
			_lijst.ItemsSource = list;
		}
	}

	private async void Zoek()
	{
		if (!LeesInstellingen())
		{
			return;
		}
		string text = (_project.SelectedItem as string) ?? "KUBO";
		if (text == "Current model (from the editor)")
		{
			Dlg.Show(this, "The layout search works for the KUBO, Octatube and Mammoet project families.", Title, MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		Requirements e = Requirements.Default(text);
		e.Massa = InvoerVenster.Getal(_kg.Text);
		AnalysisSettings a = _as.Clone();
		OptimizerSettings o = _os.Clone();
		_stop = new CancellationTokenSource();
		CancellationToken ct = _stop.Token;
		Bezig(aan: true, "Searching layouts ...");
		Progress<string> voortgang = new Progress<string>((string s) =>
		{
			_voortgang.Text = s;
		});
		List<OptimizerResult> list;
		try
		{
			list = await Task.Run(() => Optimizer.SearchLayouts(e, Optimizer.Steel, a, o, 1, 12, ct, voortgang), ct);
		}
		catch (OperationCanceledException)
		{
			Bezig(aan: false, "Search stopped.");
			return;
		}
		Bezig(aan: false, (list.Count == 0) ? "No valid layout found." : $"{list.Count} lightest layouts; the best is shown. Click a row to compare.");
		List<SimRij> list2 = new List<SimRij>();
		int num = 1;
		foreach (OptimizerResult item in list)
		{
			item.Model.RenameNodes(Naming.LogicalNodeNames(item.Model));
			DesignResult d = DesignCheck.Run(item.Model, Optimizer.Steel, _as);
			list2.Add(RijVan(num++, item.Model.Title.Split(':').Last().Trim(), item.Model, d));
		}
		_lijst.ItemsSource = list2;
		if (list.Count > 0)
		{
			Toon(list[0].Model.Clone(), "Lightest layout: " + list[0].Model.Title);
		}
	}
}
