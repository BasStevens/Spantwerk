using System.Collections.Generic;
using System.Linq;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public static class Tr
{
	private static readonly Dictionary<string, string> SupportNames = new Dictionary<string, string>
	{
		["scharnier"] = "pinned",
		["rol-horizontaal"] = "roller (slides horizontally)",
		["rol-verticaal"] = "roller (slides vertically)",
		["kogel"] = "pinned (x, y, z fixed)",
		["rol-vlak"] = "roller (z fixed only)",
		["rol-lijn-X"] = "roller along x",
		["rol-lijn-Y"] = "roller along y",
		["rol-lijn-Z"] = "roller along z"
	};

	private static readonly Dictionary<string, string> ShapeNames = new Dictionary<string, string>
	{
		["koker"] = "Box",
		["U"] = "U",
		["hoek"] = "L",
		["strip"] = "Strip",
		["2L"] = "2L",
		["2U"] = "2U",
		["buis"] = "Tube"
	};

	private static readonly Dictionary<string, string> ReqNames = new Dictionary<string, string>
	{
		["Bouwruimte"] = "Build space",
		["Vrije ruimte"] = "Free space",
		["Opleggingen op de grondplaten"] = "Supports on the base plates",
		["Last op het lastpunt"] = "Load at the load point",
		["Strooklengte"] = "Strip length",
		["Draagt de testlast"] = "Carries the test load",
		["Doorzakking"] = "Deflection",
		["model"] = "Model"
	};

	public static string Support(string key)
	{
		string value;
		return Lang.T(SupportNames.TryGetValue(key, out value) ? value : key);
	}

	public static string SupportKey(string display)
	{
		return SupportNames.FirstOrDefault((KeyValuePair<string, string> kv) => kv.Value == display || Lang.T(kv.Value) == display).Key ?? display;
	}

	public static string Shape(string vorm)
	{
		if (!ShapeNames.TryGetValue(vorm, out string value))
		{
			return vorm;
		}
		return value;
	}

	public static string ShapeLong(string vorm)
	{
		return Lang.T(vorm switch
		{
			"koker" => "Box (closed, folded)", 
			"U" => "U-profile (channel)", 
			"hoek" => "L-profile (angle)", 
			"strip" => "Flat strip", 
			"2L" => "2L (two angles back to back)", 
			"2U" => "2U (two channels back to back)", 
			"buis" => "Round tube", 
			_ => vorm, 
		});
	}

	public static string Profile(string? naam)
	{
		if (string.IsNullOrEmpty(naam))
		{
			return "-";
		}
		string[] array = naam.Split(' ');
		if (array.Length == 3 && (array[0] == "AL" || array[0] == "ST"))
		{
			return $"{((array[0] == "AL") ? "Alu" : "Steel")} {Shape(array[1])} {array[2].Replace("x", "×")}";
		}
		return naam;
	}

	public static string ProfileShort(Profiel p)
	{
		string text = Shape(p.Vorm);
		string text2;
		if (p.Vorm == "strip")
		{
			text2 = $"{p.H:0.#}×{p.T:0.#}";
		}
		else
		{
			string vorm = p.Vorm;
			bool flag = ((vorm == "2L" || vorm == "hoek") ? true : false);
			text2 = (flag ? $"{p.H:0.#}×{p.T:0.#}" : $"{p.H:0.#}×{((p.Vorm == "2U") ? ((p.B - 2.0) / 2.0) : p.B):0.#}×{p.T:0.#}");
		}
		return text + " " + text2;
	}

	public static string Material(Materiaal m)
	{
		return m.Naam switch
		{
			"Aluminium 1050A-H14 (project)" => "Aluminium 1050A-H14 (project sheet)", 
			"Staal DC01 (project)" => "Steel DC01 (project sheet)", 
			"S235 staal (koudgevormd)" => "S235 steel (cold-formed)", 
			"S355 staal (koudgevormd)" => "S355 steel (cold-formed)", 
			"S235 staal (warmgewalst)" => "S235 steel (hot-rolled)", 
			"S355 staal (warmgewalst)" => "S355 steel (hot-rolled)", 
			_ => m.Naam, 
		};
	}

	public static string MaterialShort(Materiaal? m)
	{
		string s;
		if (m == null)
		{
			s = "-";
		}
		else
		{
			s = (m.IsAlu ? "Aluminium" : "Steel");
		}
		return Lang.T(s);
	}

	public static string Governing(string? g)
	{
		return Lang.T(GovEn(g));
	}

	private static string GovEn(string? g)
	{
		switch (g)
		{
		case "":
		case null:
			return "-";
		case "vloei":
			return "yielding";
		case "plooien":
			return "local buckling";
		case "knik":
			return "flexural buckling";
		case "knik (BB.1.2)":
			return "flexural buckling (angle, BB.1.2)";
		case "knik + excentriciteit":
			return "buckling + joint eccentricity";
		case "wringknik":
			return "torsional-flexural buckling";
		case "slankheid":
			return "slenderness limit";
		case "netto doorsnede":
			return "net section (bolt holes)";
		case "aansluiting (excentrisch)":
			return "eccentric end connection";
		default:
			if (g.StartsWith("plooi+"))
			{
				return "local + " + GovEn(g.Substring(6, g.Length - 6));
			}
			return g;
		}
	}

	public static string Method(string m)
	{
		if (!m.Contains("knopen"))
		{
			if (!m.Contains("stijf"))
			{
				return m;
			}
			return "stiffness method (K u = F)";
		}
		return "method of joints";
	}

	public static string Requirement(string n)
	{
		string value;
		return Lang.T(ReqNames.TryGetValue(n, out value) ? value : n);
	}

	public static string Role(string label)
	{
		string key = new string(label.TakeWhile(char.IsLetter).ToArray());
		string value;
		return Lang.T(Naming.RoleNames.TryGetValue(key, out value) ? value : "member");
	}

	public static string Family(string fam)
	{
		return fam switch
		{
			"CHS (ronde buis)" => "CHS (round tube)", 
			"SHS (vierkante koker)" => "SHS (square hollow)", 
			"RHS (rechth. koker)" => "RHS (rectangular hollow)", 
			"Plaat koker (gesloten)" => "Sheet box (closed)", 
			"Plaat U (open)" => "Sheet U (open)", 
			"Plaat hoek L (open)" => "Sheet L (open)", 
			"Plaat strip (vlak)" => "Flat strip", 
			"Plaat 2L (rug aan rug)" => "2L back to back", 
			"Plaat 2U (rug aan rug)" => "2U back to back", 
			_ => fam, 
		};
	}
}
