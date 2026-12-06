namespace VakwerkFBD.Core.Design;

public class SheetSettings
{
	public double SteelLength { get; set; } = 1000.0;

	public double SteelWidth { get; set; } = 500.0;

	public int SteelSheets { get; set; } = 1;

	public double AluLength { get; set; } = 1000.0;

	public double AluWidth { get; set; } = 500.0;

	public int AluSheets { get; set; } = 1;

	public double Kerf { get; set; } = 2.0;

	public double MaxStrip { get; set; } = 990.0;

	public double SpliceOverlap { get; set; } = 40.0;

	public SheetSettings Clone()
	{
		return (SheetSettings)MemberwiseClone();
	}

	public (double L, double W, int N) For(bool alu)
	{
		if (!alu)
		{
			return (L: SteelLength, W: SteelWidth, N: SteelSheets);
		}
		return (L: AluLength, W: AluWidth, N: AluSheets);
	}
}
