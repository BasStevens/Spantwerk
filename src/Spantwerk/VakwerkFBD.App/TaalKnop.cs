using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace VakwerkFBD.App;

public static class TaalKnop
{
	public static Action<string>? Wissel { get; set; }

	public static Border Maak(bool donker)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		(string, string, string)[] array = new (string, string, string)[2]
		{
			("en", "EN", "English"),
			("nl", "NL", "Nederlands")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			string code = tuple.Item1;
			string item = tuple.Item2;
			string item2 = tuple.Item3;
			bool actief = AppSettings.Current.Language == code;
			Button button = new Button
			{
				Content = new TextBlock
				{
					Text = item,
					FontWeight = FontWeights.SemiBold,
					FontSize = 12.0,
					Foreground = (actief ? Brushes.White : (donker ? Stijl.KopbalkTekst : Kleuren.Tekst))
				},
				ToolTip = item2,
				Padding = new Thickness(10.0, 3.0, 10.0, 3.0),
				BorderThickness = new Thickness(0.0),
				Cursor = Cursors.Hand,
				Background = (actief ? Stijl.Accent : Brushes.Transparent),
				Template = Sjabloon()
			};
			button.Click += (object _, RoutedEventArgs _) =>
			{
				if (!actief)
				{
					Wissel?.Invoke(code);
				}
			};
			stackPanel.Children.Add(button);
		}
		return new Border
		{
			Child = stackPanel,
			CornerRadius = new CornerRadius(7.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(2.0),
			BorderBrush = (donker ? Kleuren.B("#ffffff", 0.3) : Stijl.Rand),
			Background = (donker ? Kleuren.B("#ffffff", 0.06) : Stijl.Paneel),
			VerticalAlignment = VerticalAlignment.Center,
			ToolTip = "Language / Taal"
		};
	}

	private static ControlTemplate Sjabloon()
	{
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(5.0));
		frameworkElementFactory.SetBinding(Border.BackgroundProperty, new Binding("Background")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.PaddingProperty, new Binding("Padding")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		return new ControlTemplate(typeof(Button))
		{
			VisualTree = frameworkElementFactory
		};
	}
}
