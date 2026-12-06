using System;
using System.Collections.Generic;
using System.Linq;

namespace VakwerkFBD.Core.Model;

public static class Naming
{
	public static readonly IReadOnlyDictionary<string, string> RoleNames = new Dictionary<string, string>
	{
		["TC"] = "top chord",
		["BC"] = "bottom chord",
		["V"] = "vertical",
		["D"] = "diagonal",
		["LG"] = "support leg",
		["C"] = "chord",
		["P"] = "purlin",
		["X"] = "bracing"
	};

	private const double Tol = 1E-06;

	public static Dictionary<Member, string> Roles(Truss t)
	{
		Dictionary<Member, string> dictionary = new Dictionary<Member, string>();
		if (t.Dim == 2)
		{
			(List<string> boven, List<string> onder) tuple = Spanten3D.BovenOnder(t);
			List<string> item = tuple.boven;
			List<string> item2 = tuple.onder;
			HashSet<string> hashSet = new HashSet<string>(item);
			HashSet<string> hashSet2 = new HashSet<string>(item2);
			{
				foreach (Member member in t.Members)
				{
					Vec3 vec = t.P(member.A);
					Vec3 vec2 = t.P(member.B);
					bool flag = Math.Abs(vec.X - vec2.X) < 1E-06;
					bool flag2 = Math.Abs(vec.Y - vec2.Y) < 1E-06;
					bool flag3 = t.SupportsByNode.ContainsKey(member.A) ^ t.SupportsByNode.ContainsKey(member.B);
					string value;
					if (!flag && hashSet.Contains(member.A) && hashSet.Contains(member.B) && (!hashSet2.Contains(member.A) || !hashSet2.Contains(member.B)))
					{
						value = "TC";
					}
					else if (!flag && hashSet2.Contains(member.A) && hashSet2.Contains(member.B))
					{
						value = "BC";
					}
					else if (flag3 && !flag2)
					{
						value = "LG";
					}
					else
					{
						value = ((!flag) ? "D" : "V");
					}
					dictionary[member] = value;
				}
				return dictionary;
			}
		}
		foreach (Member member2 in t.Members)
		{
			Vec3 vec3 = t.P(member2.A);
			Vec3 vec4 = t.P(member2.B);
			double num = Math.Abs(vec3.X - vec4.X);
			double num2 = Math.Abs(vec3.Y - vec4.Y);
			double num3 = Math.Abs(vec3.Z - vec4.Z);
			bool flag4 = t.SupportsByNode.ContainsKey(member2.A) ^ t.SupportsByNode.ContainsKey(member2.B);
			string value2;
			if (num2 > 1E-06 && num < 1E-06 && num3 < 1E-06)
			{
				value2 = "P";
			}
			else if (num2 > 1E-06)
			{
				value2 = "X";
			}
			else if (flag4 && num3 > 1E-06)
			{
				value2 = "LG";
			}
			else if (num < 1E-06)
			{
				value2 = "V";
			}
			else
			{
				value2 = ((!(num3 < 1E-06)) ? "D" : "C");
			}
			dictionary[member2] = value2;
		}
		return dictionary;
	}

	public static Dictionary<Member, string> MemberLabels(Truss t)
	{
		Dictionary<Member, string> source = Roles(t);
		Dictionary<Member, string> dictionary = new Dictionary<Member, string>();
		foreach (IGrouping<string, KeyValuePair<Member, string>> item in from kv in source
			group kv by kv.Value)
		{
			int num = 1;
			foreach (KeyValuePair<Member, string> item2 in (t.Dim == 2) ? (from kv in item
				orderby Math.Round(Mid(t, kv.Key).X, 6), Mid(t, kv.Key).Y
				select kv) : (from kv in item
				orderby Math.Round(Mid(t, kv.Key).Y, 6), Math.Round(Mid(t, kv.Key).X, 6), Mid(t, kv.Key).Z
				select kv))
			{
				dictionary[item2.Key] = item.Key + num++;
			}
		}
		return dictionary;
	}

	private static Vec3 Mid(Truss t, Member m)
	{
		return (t.P(m.A) + t.P(m.B)) * 0.5;
	}

	public static Dictionary<string, string> LogicalNodeNames(Truss t)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		Dictionary<string, int> tel = new Dictionary<string, int>();
		if (t.Dim == 2)
		{
			(List<string> boven, List<string> onder) tuple = Spanten3D.BovenOnder(t);
			List<string> item = tuple.boven;
			List<string> item2 = tuple.onder;
			HashSet<string> hashSet = new HashSet<string>(item);
			HashSet<string> hashSet2 = new HashSet<string>(item2);
			HashSet<string> hashSet3 = new HashSet<string>(t.Members.SelectMany((Member m) => new string[2] { m.A, m.B }));
			foreach (KeyValuePair<string, Vec3> item3 in from kv in t.Nodes
				orderby Math.Round(kv.Value.X, 6), kv.Value.Y
				select kv)
			{
				string key = item3.Key;
				string p;
				if (t.SupportsByNode.ContainsKey(key))
				{
					p = "S";
				}
				else if (hashSet3.Contains(key))
				{
					if (hashSet.Contains(key) && !hashSet2.Contains(key))
					{
						p = "T";
					}
					else
					{
						p = ((!hashSet2.Contains(key) || hashSet.Contains(key)) ? "N" : "B");
					}
				}
				else
				{
					p = "N";
				}
				dictionary[key] = Next(p);
			}
		}
		else
		{
			foreach (KeyValuePair<string, Vec3> item4 in from kv in t.Nodes
				orderby Math.Round(kv.Value.Y, 6), Math.Round(kv.Value.X, 6), kv.Value.Z
				select kv)
			{
				dictionary[item4.Key] = Next(t.SupportsByNode.ContainsKey(item4.Key) ? "S" : "N");
			}
		}
		return dictionary;
		string Next(string text)
		{
			tel[text] = ((!tel.TryGetValue(text, out var value)) ? 1 : (value + 1));
			return text + tel[text];
		}
	}
}
