using System;
using System.Collections.Generic;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Project;

public static class Generators
{
	public static readonly string[] Types = new string[7] { "Warren", "Modified Warren", "Pratt", "Howe", "K-truss", "Fink", "Arch (parabolic)" };

	public static Truss Make(string type, double span, double height, int panels, double loadPerNode)
	{
		return type switch
		{
			"Warren" => Rename(Templates.Warren(span, height, panels, loadPerNode)), 
			"Modified Warren" => ModifiedWarren(span, height, panels, loadPerNode), 
			"Pratt" => Rename(Templates.Pratt(span, height, panels, loadPerNode)), 
			"Howe" => Rename(Templates.Howe(span, height, panels, loadPerNode)), 
			"K-truss" => KTruss(span, height, Math.Max(2, panels), loadPerNode), 
			"Fink" => Fink(span, height, loadPerNode), 
			"Arch (parabolic)" => Arch(span, height, Math.Max(2, panels), loadPerNode), 
			_ => throw new ArgumentException("Unknown truss type: " + type), 
		};
	}

	private static Truss Rename(Truss t)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (string nodeName in t.NodeNames)
		{
			string value;
			if (!nodeName.StartsWith("O"))
			{
				if (!nodeName.StartsWith("B"))
				{
					value = nodeName;
				}
				else
				{
					string text = nodeName;
					value = "T" + text.Substring(1, text.Length - 1);
				}
			}
			else
			{
				string text = nodeName;
				value = "B" + text.Substring(1, text.Length - 1);
			}
			dictionary[nodeName] = value;
		}
		t.RenameNodes(dictionary);
		return t;
	}

	private static void Pin(Truss t, string left, string right)
	{
		t.AddSupport(left, "scharnier");
		t.AddSupport(right, "rol-horizontaal");
	}

	public static Truss ModifiedWarren(double span, double h, int v, double q)
	{
		Truss truss = new Truss
		{
			Title = $"Modified Warren truss {span:0.##} m"
		};
		v = Math.Max(2, v);
		double num = span / (double)v;
		for (int i = 0; i <= v; i++)
		{
			truss.AddNode($"B{i + 1}", (double)i * num, 0.0);
			truss.AddNode($"T{i + 1}", (double)i * num, h);
		}
		for (int j = 0; j < v; j++)
		{
			truss.AddMember($"B{j + 1}", $"B{j + 2}");
			truss.AddMember($"T{j + 1}", $"T{j + 2}");
		}
		for (int k = 0; k <= v; k++)
		{
			truss.AddMember($"B{k + 1}", $"T{k + 1}");
		}
		for (int l = 0; l < v; l++)
		{
			if (l % 2 == 0)
			{
				truss.AddMember($"B{l + 1}", $"T{l + 2}");
			}
			else
			{
				truss.AddMember($"T{l + 1}", $"B{l + 2}");
			}
		}
		Pin(truss, "B1", $"B{v + 1}");
		for (int m = 1; m < v; m++)
		{
			truss.AddLoad($"T{m + 1}", 0.0, 0.0 - q);
		}
		return truss;
	}

	public static Truss KTruss(double span, double h, int v, double q)
	{
		Truss truss = new Truss
		{
			Title = $"K-truss {span:0.##} m"
		};
		double num = span / (double)v;
		for (int i = 0; i <= v; i++)
		{
			truss.AddNode($"B{i + 1}", (double)i * num, 0.0);
			truss.AddNode($"T{i + 1}", (double)i * num, h);
			if (i > 0 && i < v)
			{
				truss.AddNode($"M{i + 1}", (double)i * num, h / 2.0);
			}
		}
		for (int j = 0; j < v; j++)
		{
			truss.AddMember($"B{j + 1}", $"B{j + 2}");
			truss.AddMember($"T{j + 1}", $"T{j + 2}");
		}
		truss.AddMember("B1", "T1");
		truss.AddMember($"B{v + 1}", $"T{v + 1}");
		double num2 = (double)v / 2.0;
		for (int k = 1; k < v; k++)
		{
			truss.AddMember($"B{k + 1}", $"M{k + 1}");
			truss.AddMember($"M{k + 1}", $"T{k + 1}");
			string text = (((double)k <= num2) ? $"{k}" : $"{k + 2}");
			truss.AddMember($"M{k + 1}", "B" + text);
			truss.AddMember($"M{k + 1}", "T" + text);
		}
		if (v % 2 == 0)
		{
			int num3 = v / 2 + 1;
			truss.AddMember($"M{num3}", $"B{num3 + 1}");
		}
		Pin(truss, "B1", $"B{v + 1}");
		for (int l = 1; l < v; l++)
		{
			truss.AddLoad($"T{l + 1}", 0.0, 0.0 - q);
		}
		AutoMembers.Apply(truss, minimal: true);
		return truss;
	}

	public static Truss Fink(double span, double h, double q)
	{
		Truss truss = new Truss
		{
			Title = $"Fink roof truss {span:0.##} m"
		};
		truss.AddNode("S1", 0.0, 0.0);
		truss.AddNode("B1", span / 3.0, 0.0);
		truss.AddNode("B2", 2.0 * span / 3.0, 0.0);
		truss.AddNode("S2", span, 0.0);
		truss.AddNode("T1", span / 4.0, h / 2.0);
		truss.AddNode("T2", span / 2.0, h);
		truss.AddNode("T3", 3.0 * span / 4.0, h / 2.0);
		(string, string)[] array = new (string, string)[11]
		{
			("S1", "B1"),
			("B1", "B2"),
			("B2", "S2"),
			("S1", "T1"),
			("T1", "T2"),
			("T2", "T3"),
			("T3", "S2"),
			("T1", "B1"),
			("B1", "T2"),
			("T2", "B2"),
			("B2", "T3")
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (a, b) = array[i];
			truss.AddMember(a, b);
		}
		Pin(truss, "S1", "S2");
		string[] array2 = new string[3] { "T1", "T2", "T3" };
		foreach (string name in array2)
		{
			truss.AddLoad(name, 0.0, 0.0 - q);
		}
		return truss;
	}

	public static Truss Arch(double span, double h, int v, double q)
	{
		Truss truss = new Truss
		{
			Title = $"Arch truss {span:0.##} m"
		};
		double num = span / (double)v;
		for (int i = 0; i <= v; i++)
		{
			double num2 = (double)i * num;
			double num3 = num2 / span;
			truss.AddNode($"B{i + 1}", num2, 0.0);
			if (i > 0 && i < v)
			{
				truss.AddNode($"T{i + 1}", num2, 4.0 * h * num3 * (1.0 - num3));
			}
		}
		for (int j = 0; j < v; j++)
		{
			truss.AddMember($"B{j + 1}", $"B{j + 2}");
			truss.AddMember(Top(j), Top(j + 1));
		}
		for (int k = 1; k < v; k++)
		{
			truss.AddMember($"B{k + 1}", $"T{k + 1}");
		}
		double num4 = (double)v / 2.0;
		for (int l = 1; l < v - 1; l++)
		{
			if ((double)l < num4)
			{
				truss.AddMember($"T{l + 1}", $"B{l + 2}");
			}
			else
			{
				truss.AddMember($"B{l + 1}", $"T{l + 2}");
			}
		}
		Pin(truss, "B1", $"B{v + 1}");
		truss.AddLoad($"B{v / 2 + 1}", 0.0, 0.0 - q);
		AutoMembers.Apply(truss, minimal: true);
		return truss;
		string Top(int num5)
		{
			if (num5 != 0 && num5 != v)
			{
				return $"T{num5 + 1}";
			}
			return $"B{num5 + 1}";
		}
	}
}
