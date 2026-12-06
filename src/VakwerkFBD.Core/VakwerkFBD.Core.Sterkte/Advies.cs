using System;
using System.Collections.Generic;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Sterkte;

public class Advies
{
	public Materiaal Mat { get; init; }

	public List<AdviesRij> Rijen { get; } = new List<AdviesRij>();

	public double Totaal { get; set; }

	public Profiel? Uniform { get; set; }

	public double? UniformMassa { get; set; }

	public List<Member> Ontbreekt { get; } = new List<Member>();

	public string[] Families { get; init; } = Array.Empty<string>();

	public double Beta { get; init; } = 1.0;

	public bool Uitgebreid { get; init; }
}
