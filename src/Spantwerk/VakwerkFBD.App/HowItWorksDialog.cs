using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VakwerkFBD.App;

public class HowItWorksDialog : Window
{
	public HowItWorksDialog(Window owner)
	{
		Owner = owner;
		Title = "How it works";
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		SizeToContent = SizeToContent.Height;
		Width = 600.0;
		ResizeMode = ResizeMode.NoResize;
		Background = Stijl.Paneel;
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 13.0;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(26.0, 20.0, 26.0, 18.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		dockPanel.Children.Add(new TextBlock
		{
			Text = "\ue946",
			FontFamily = Stijl.Iconen,
			FontSize = 22.0,
			Foreground = Stijl.Accent,
			Margin = new Thickness(0.0, 2.0, 10.0, 0.0)
		});
		dockPanel.Children.Add(new TextBlock
		{
			Text = "How Spantwerk works",
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "From an idea to the lightest truss that carries the test load, in five steps.",
			Foreground = Stijl.TekstZacht,
			Margin = new Thickness(0.0, 0.0, 0.0, 14.0),
			TextWrapping = TextWrapping.Wrap
		});
		(string, string, string)[] array = new (string, string, string)[5]
		{
			("1", "Start", "Pick a project template (KUBO, Octatube, Mammoet) or a truss generator on the start screen, or draw yourself: Node, then Member. Symmetry (M) mirrors everything you draw; Auto members (A) connects your nodes."),
			("2", "Supports and load", "Choose Support or Load and click a node. Analysis > Test load puts the 70 kg on the load point."),
			("3", "Solve (F5)", "Member forces, reactions and deflection. Colour by Utilisation shows a heat map from green (easy) to red (critical), with a legend."),
			("4", "Optimize (F6)", "Every member gets the lightest profile in steel or aluminium: flat strip, L, U, box, 2L or 2U, with safety factor, buckling, bolts and the available sheets taken into account. Click a member to change its profile yourself."),
			("5", "Check and build", "Requirements shows what the project demands. Cutting plan nests the strips on the sheets; Report makes the calculation report, bill of materials, cutting list and a SolidWorks export.")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			string item3 = tuple.Item3;
			DockPanel dockPanel2 = new DockPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
			};
			Border element = new Border
			{
				Width = 28.0,
				Height = 28.0,
				CornerRadius = new CornerRadius(14.0),
				Background = Stijl.AccentZacht,
				Margin = new Thickness(0.0, 0.0, 12.0, 0.0),
				VerticalAlignment = VerticalAlignment.Top,
				Child = new TextBlock
				{
					Text = item,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					Foreground = Stijl.Accent,
					FontWeight = FontWeights.Bold
				}
			};
			DockPanel.SetDock(element, Dock.Left);
			dockPanel2.Children.Add(element);
			StackPanel element2 = new StackPanel
			{
				Children = 
				{
					(UIElement)new TextBlock
					{
						Text = item2,
						FontWeight = FontWeights.SemiBold
					},
					(UIElement)new TextBlock
					{
						Text = item3,
						TextWrapping = TextWrapping.Wrap,
						Foreground = Kleuren.Tekst
					}
				}
			};
			dockPanel2.Children.Add(element2);
			stackPanel.Children.Add(dockPanel2);
		}
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Mouse: wheel = zoom, right-drag = pan; in 3D left-drag = rotate.  Shortcuts: Report > Shortcuts.",
			Foreground = Stijl.TekstZacht,
			FontSize = 12.0,
			Margin = new Thickness(0.0, 2.0, 0.0, 14.0),
			TextWrapping = TextWrapping.Wrap
		});
		DockPanel dockPanel3 = new DockPanel();
		CheckBox vink = new CheckBox
		{
			Content = "Don't show this again at start-up",
			IsChecked = !AppSettings.Current.ShowHowItWorks,
			VerticalAlignment = VerticalAlignment.Center
		};
		Button button = Stijl.Tekstknop("Got it", () =>
		{
			Close();
		}, accent: true, 110.0);
		button.IsDefault = true;
		button.IsCancel = true;
		DockPanel.SetDock(button, Dock.Right);
		dockPanel3.Children.Add(button);
		dockPanel3.Children.Add(vink);
		stackPanel.Children.Add(dockPanel3);
		Content = stackPanel;
		Closed += (object? _, EventArgs _) =>
		{
			AppSettings.Current.ShowHowItWorks = vink.IsChecked != true;
			AppSettings.Current.Save();
		};
	}
}
