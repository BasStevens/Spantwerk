using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VakwerkFBD.App;

public class InvoerVenster : Window
{
	private readonly Dictionary<string, Control> _inv = new Dictionary<string, Control>();

	public Dictionary<string, string>? Result { get; private set; }

	private InvoerVenster(Window? owner, string titel, IReadOnlyList<Veld> velden, string? uitleg)
	{
		Title = titel;
		Owner = owner;
		WindowStartupLocation = ((owner == null) ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner);
		SizeToContent = SizeToContent.WidthAndHeight;
		ResizeMode = ResizeMode.NoResize;
		MaxHeight = 820.0;
		Background = Stijl.Paneel;
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 12.5;
		Stijl.Toepassen(this);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(18.0, 16.0, 18.0, 14.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = titel,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		});
		if (!string.IsNullOrWhiteSpace(uitleg))
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = uitleg,
				TextWrapping = TextWrapping.Wrap,
				MaxWidth = 500.0,
				Foreground = Kleuren.TekstZacht,
				Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
			});
		}
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = new GridLength(240.0)
				}
			}
		};
		for (int i = 0; i < velden.Count; i++)
		{
			Veld veld = velden[i];
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			TextBlock element = new TextBlock
			{
				Text = veld.Label,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0, 4.0, 12.0, 4.0),
				MaxWidth = 300.0,
				TextWrapping = TextWrapping.Wrap
			};
			Grid.SetRow(element, i);
			grid.Children.Add(element);
			Control control;
			if (veld.Keuzes == Veld.JaNee)
			{
				control = new CheckBox
				{
					IsChecked = (veld.Default == "yes"),
					Margin = new Thickness(0.0, 5.0, 0.0, 5.0),
					VerticalAlignment = VerticalAlignment.Center
				};
			}
			else if (veld.Keuzes != null)
			{
				ComboBox comboBox = new ComboBox
				{
					ItemsSource = veld.Keuzes,
					SelectedItem = veld.Default,
					Margin = new Thickness(0.0, 3.0, 0.0, 3.0)
				};
				if (comboBox.SelectedItem == null && veld.Keuzes.Length != 0)
				{
					comboBox.SelectedIndex = 0;
				}
				control = comboBox;
			}
			else
			{
				control = new TextBox
				{
					Text = veld.Default,
					Margin = new Thickness(0.0, 3.0, 0.0, 3.0)
				};
			}
			Grid.SetRow(control, i);
			Grid.SetColumn(control, 1);
			grid.Children.Add(control);
			_inv[veld.Key] = control;
		}
		ScrollViewer element2 = new ScrollViewer
		{
			Content = grid,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			MaxHeight = 600.0
		};
		stackPanel.Children.Add(element2);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		Button button = Stijl.Tekstknop("OK", () =>
		{
			Result = _inv.ToDictionary((KeyValuePair<string, Control> kv) => kv.Key, (KeyValuePair<string, Control> kv) =>
			{
				Control value = kv.Value;
				if (value is ComboBox { SelectedItem: var selectedItem })
				{
					return selectedItem?.ToString() ?? "";
				}
				if (value is CheckBox { IsChecked: var isChecked })
				{
					return (isChecked == true) ? "yes" : "no";
				}
				return (!(value is TextBox { Text: var text })) ? "" : text;
			});
			DialogResult = true;
		}, accent: true);
		button.IsDefault = true;
		Button button2 = Stijl.Tekstknop("Cancel", () =>
		{
			DialogResult = false;
		});
		button2.IsCancel = true;
		stackPanel2.Children.Add(button2);
		stackPanel2.Children.Add(button);
		stackPanel.Children.Add(stackPanel2);
		Content = stackPanel;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			if (_inv.Count > 0)
			{
				_inv.Values.First().Focus();
			}
		};
	}

	public static Dictionary<string, string>? Vraag(Window? owner, string titel, IReadOnlyList<Veld> velden, string? uitleg = null)
	{
		InvoerVenster invoerVenster = new InvoerVenster(owner, titel, velden, uitleg);
		if (invoerVenster.ShowDialog() != true)
		{
			return null;
		}
		return invoerVenster.Result;
	}

	public static double Getal(string s)
	{
		s = s.Trim().Replace(',', '.');
		return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	public static string Tekst(double v)
	{
		return v.ToString("0.######", CultureInfo.InvariantCulture);
	}
}
