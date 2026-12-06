using System;
using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.Core.Design;

public static class Nesting
{
	private class Shelf
	{
		public double Y;

		public double H;

		public double X;
	}

	public static List<CutPiece> Pieces(Truss t, Materiaal fallback, IReadOnlyDictionary<Member, string> labels, SheetSettings s)
	{
		List<CutPiece> list = new List<CutPiece>();
		foreach (Member member in t.Members)
		{
			Profiel profiel = DesignCheck.ProfileOf(t, member);
			if (profiel == null || !profiel.Project)
			{
				continue;
			}
			Materiaal materiaal = DesignCheck.MaterialOf(profiel, fallback);
			double num = t.Length(member) * 1000.0;
			string text = (labels.TryGetValue(member, out string value) ? value : member.ToString());
			int num2 = ((!(num > s.MaxStrip)) ? 1 : ((int)Math.Ceiling((num + s.SpliceOverlap) / s.MaxStrip)));
			double length = ((num2 == 1) ? num : ((num + (double)(num2 - 1) * s.SpliceOverlap) / (double)num2));
			for (int i = 0; i < profiel.Pieces; i++)
			{
				for (int j = 0; j < num2; j++)
				{
					string text2 = text;
					string text3;
					if (profiel.Pieces > 1)
					{
						text3 = ((i == 0) ? "a" : "b");
					}
					else
					{
						text3 = "";
					}
					string id = text2 + text3 + ((num2 > 1) ? $".{j + 1}" : "");
					list.Add(new CutPiece(id, text, profiel.Naam, profiel.Vorm, materiaal.IsAlu, profiel.Strook, length, num2 > 1));
				}
			}
		}
		return list;
	}

	public static NestingResult Nest(List<CutPiece> pieces, SheetSettings s)
	{
		NestingResult nestingResult = new NestingResult
		{
			Pieces = pieces
		};
		bool[] array = new bool[2] { false, true };
		foreach (bool alu in array)
		{
			(double L, double W, int N) tuple = s.For(alu);
			double item = tuple.L;
			double item2 = tuple.W;
			int item3 = tuple.N;
			List<CutPiece> list = (from p in pieces
				where p.Alu == alu
				orderby p.Width descending, p.Length descending
				select p).ToList();
			List<(SheetLayout, List<Shelf>)> list2 = new List<(SheetLayout, List<Shelf>)>();
			foreach (CutPiece item6 in list)
			{
				if (item6.Length > item || item6.Width > item2)
				{
					nestingResult.TooLarge.Add(item6);
					continue;
				}
				bool flag = false;
				foreach (var (sheetLayout, list3) in list2)
				{
					foreach (Shelf item7 in list3)
					{
						if (item7.H >= item6.Width - 1E-09 && item7.X + item6.Length <= item + 1E-09)
						{
							sheetLayout.Pieces.Add(new PlacedPiece(item6, item7.X, item7.Y));
							item7.X += item6.Length + s.Kerf;
							flag = true;
							break;
						}
					}
					if (flag)
					{
						break;
					}
					double num = ((list3.Count == 0) ? 0.0 : (list3.Max((Shelf x) => x.Y + x.H) + s.Kerf));
					if (num + item6.Width <= item2 + 1E-09)
					{
						Shelf item4 = new Shelf
						{
							Y = num,
							H = item6.Width,
							X = item6.Length + s.Kerf
						};
						list3.Add(item4);
						sheetLayout.Pieces.Add(new PlacedPiece(item6, 0.0, num));
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					SheetLayout sheetLayout2 = new SheetLayout
					{
						Alu = alu,
						Index = list2.Count + 1,
						Length = item,
						Width = item2,
						Extra = (list2.Count >= item3)
					};
					List<Shelf> item5 = new List<Shelf>
					{
						new Shelf
						{
							Y = 0.0,
							H = item6.Width,
							X = item6.Length + s.Kerf
						}
					};
					sheetLayout2.Pieces.Add(new PlacedPiece(item6, 0.0, 0.0));
					list2.Add((sheetLayout2, item5));
				}
			}
			nestingResult.Sheets.AddRange(list2.Select(((SheetLayout sheet, List<Shelf> shelves) x) => x.sheet));
		}
		return nestingResult;
	}
}
