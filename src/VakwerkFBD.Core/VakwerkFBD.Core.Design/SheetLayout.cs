using System.Collections.Generic;
using System.Linq;

namespace VakwerkFBD.Core.Design;

public class SheetLayout
{
	public bool Alu { get; init; }

	public int Index { get; init; }

	public double Length { get; init; }

	public double Width { get; init; }

	public bool Extra { get; init; }

	public List<PlacedPiece> Pieces { get; } = new List<PlacedPiece>();

	public double UsedArea => Pieces.Sum((PlacedPiece p) => p.Piece.Width * p.Piece.Length);

	public double Utilisation => UsedArea / (Length * Width);
}
