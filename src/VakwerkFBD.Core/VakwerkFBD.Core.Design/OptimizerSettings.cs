using System.Collections.Generic;

namespace VakwerkFBD.Core.Design;

public class OptimizerSettings
{
	public bool UseSteel { get; set; } = true;

	public bool UseAluminium { get; set; } = true;

	public HashSet<string> Shapes { get; set; } = new HashSet<string> { "strip", "hoek", "U", "koker", "2L", "2U" };

	public double Thickness { get; set; } = 1.5;

	public double[] SteelThicknesses { get; set; } = new double[2] { 1.0, 1.5 };

	public double[] AluThicknesses { get; set; } = new double[3] { 1.0, 1.5, 2.0 };

	public double MinSize { get; set; } = 10.0;

	public double MaxSize { get; set; } = 60.0;

	public double Step { get; set; } = 5.0;

	public double MaxUtil { get; set; } = 1.0;

	public bool RespectSheets { get; set; } = true;

	public int Iterations { get; set; } = 6;

	public SheetSettings Sheets { get; set; } = new SheetSettings();

	public OptimizerSettings Clone()
	{
		OptimizerSettings optimizerSettings = (OptimizerSettings)MemberwiseClone();
		optimizerSettings.Shapes = new HashSet<string>(Shapes);
		optimizerSettings.Sheets = Sheets.Clone();
		optimizerSettings.SteelThicknesses = (double[])SteelThicknesses.Clone();
		optimizerSettings.AluThicknesses = (double[])AluThicknesses.Clone();
		return optimizerSettings;
	}
}
