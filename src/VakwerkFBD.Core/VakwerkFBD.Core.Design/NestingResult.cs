using System.Collections.Generic;
using System.Linq;

namespace VakwerkFBD.Core.Design;

public class NestingResult
{
	public List<CutPiece> Pieces { get; init; } = new List<CutPiece>();

	public List<SheetLayout> Sheets { get; } = new List<SheetLayout>();

	public List<CutPiece> TooLarge { get; } = new List<CutPiece>();

	public bool Fits
	{
		get
		{
			if (TooLarge.Count == 0)
			{
				return Sheets.All((SheetLayout s) => !s.Extra);
			}
			return false;
		}
	}

	public int SheetsNeeded(bool alu)
	{
		return Enumerable.Count(Sheets, (SheetLayout s) => s.Alu == alu);
	}

	public double Area(bool alu)
	{
		return Pieces.Where((CutPiece p) => p.Alu == alu).Sum((CutPiece p) => p.Width * p.Length);
	}
}
