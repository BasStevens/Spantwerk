using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace VakwerkFBD.App;

public static class Program
{
	[STAThread]
	public static void Main(string[] args)
	{
		Application application = new Application();
		application.ShutdownMode = ShutdownMode.OnMainWindowClose;
		application.DispatcherUnhandledException += (object _, DispatcherUnhandledExceptionEventArgs e) =>
		{
			MessageBox.Show(e.Exception.Message, Lang.T("Unexpected error"), MessageBoxButton.OK, MessageBoxImage.Hand);
			e.Handled = true;
		};
		Lang.Install();
		MainWindow mainWindow = new MainWindow();
		if (args.Length >= 5 && args[0] == "--restore" && File.Exists(args[1]))
		{
			mainWindow.Herstel(args[1], args[2], args[3] == "1", args[4] == "welcome");
		}
		else if (args.Length != 0 && File.Exists(args[0]))
		{
			mainWindow.OpenFile(args[0]);
		}
		application.Run(mainWindow);
	}
}
