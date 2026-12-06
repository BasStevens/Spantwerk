using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VakwerkFBD.App;

public class AppSettings
{
	public string Language { get; set; } = "en";

	public bool ShowWelcome { get; set; } = true;

	public bool ShowHowItWorks { get; set; } = true;

	public List<string> RecentFiles { get; set; } = new List<string>();

	public string Backdrop { get; set; } = "Workshop";

	public string? BackdropImage { get; set; }

	public double[] BackdropImageRect { get; set; } = new double[4] { 0.0, -0.1, 1.2, 1.3 };

	public string ColorMode { get; set; } = "Utilisation";

	public bool AutoConnect { get; set; }

	public bool Symmetry { get; set; }

	public string Snap { get; set; } = "Auto";

	private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spantwerk");

	private static string File => Path.Combine(Folder, "settings.json");

	public static AppSettings Current { get; private set; } = Load();

	private static AppSettings Load()
	{
		try
		{
			if (System.IO.File.Exists(File))
			{
				return JsonSerializer.Deserialize<AppSettings>(System.IO.File.ReadAllText(File)) ?? new AppSettings();
			}
		}
		catch (Exception)
		{
		}
		return new AppSettings();
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Folder);
			System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception)
		{
		}
	}

	public void AddRecent(string path)
	{
		RecentFiles.RemoveAll((string p) => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
		RecentFiles.Insert(0, path);
		if (RecentFiles.Count > 10)
		{
			RecentFiles.RemoveRange(10, RecentFiles.Count - 10);
		}
		Save();
	}
}
