using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;

namespace VakwerkFBD.Core.IO;

public static class VwpFile
{
	public const string AppName = "VakwerkFBD";

	public const string Version = "4.0.0-csharp";

	private static readonly string[] Known = new string[11]
	{
		"app", "versie", "dim", "titel", "eenheid", "knopen", "staven", "opleggingen", "belastingen", "profielen",
		"projecteisen"
	};

	public static Truss Load(string path)
	{
		return FromJson(File.ReadAllText(path));
	}

	public static void Save(string path, Truss t)
	{
		File.WriteAllText(path, ToJson(t));
	}

	private static double Num(JsonNode? n)
	{
		if (n != null)
		{
			if (n.GetValueKind() != JsonValueKind.String)
			{
				return n.GetValue<double>();
			}
			return double.Parse(n.GetValue<string>(), CultureInfo.InvariantCulture);
		}
		return 0.0;
	}

	private static Vec3 V3(JsonArray? a)
	{
		if (a == null)
		{
			return Vec3.Zero;
		}
		return new Vec3((a.Count > 0) ? Num(a[0]) : 0.0, (a.Count > 1) ? Num(a[1]) : 0.0, (a.Count > 2) ? Num(a[2]) : 0.0);
	}

	public static Truss FromJson(string json)
	{
		JsonObject jsonObject = JsonNode.Parse(json)?.AsObject() ?? throw new InvalidDataException("Not a valid project file.");
		JsonNode jsonNode = jsonObject["dim"];
		Truss truss = new Truss((jsonNode != null) ? ((int)Num(jsonNode)) : 2)
		{
			Title = (jsonObject["titel"]?.GetValue<string>() ?? "Vakwerk"),
			ForceUnit = (jsonObject["eenheid"]?.GetValue<string>() ?? "kN")
		};
		if (jsonObject["knopen"] is JsonObject jsonObject2)
		{
			foreach (KeyValuePair<string, JsonNode> item in jsonObject2)
			{
				Vec3 vec = V3(item.Value as JsonArray);
				truss.AddNode(item.Key, vec.X, vec.Y, vec.Z);
			}
		}
		if (jsonObject["staven"] is JsonArray source)
		{
			foreach (JsonArray item2 in source.OfType<JsonArray>())
			{
				string value = item2[0].GetValue<string>();
				string value2 = item2[1].GetValue<string>();
				if (truss.HasNode(value) && truss.HasNode(value2) && !truss.FindMember(value, value2).HasValue)
				{
					truss.Members.Add(new Member(value, value2));
				}
			}
		}
		if (jsonObject["opleggingen"] is JsonObject jsonObject3)
		{
			foreach (KeyValuePair<string, JsonNode> item3 in jsonObject3)
			{
				if (truss.HasNode(item3.Key) && item3.Value != null)
				{
					truss.SupportsByNode[item3.Key] = item3.Value.GetValue<string>();
				}
			}
		}
		if (jsonObject["belastingen"] is JsonObject jsonObject4)
		{
			foreach (KeyValuePair<string, JsonNode> item4 in jsonObject4)
			{
				if (truss.HasNode(item4.Key))
				{
					truss.Loads[item4.Key] = V3(item4.Value as JsonArray);
				}
			}
		}
		if (jsonObject["profielen"] is JsonObject jsonObject5)
		{
			foreach (KeyValuePair<string, JsonNode> item5 in jsonObject5)
			{
				string[] array = item5.Key.Split('|', 2);
				if (array.Length == 2 && item5.Value != null)
				{
					truss.Profiles[new Member(array[0], array[1])] = item5.Value.GetValue<string>();
				}
			}
		}
		if (jsonObject["projecteisen"] is JsonObject node)
		{
			truss.Eisen = node.Deserialize<Requirements>();
		}
		JsonObject jsonObject6 = new JsonObject();
		foreach (KeyValuePair<string, JsonNode> item6 in jsonObject)
		{
			if (!Enumerable.Contains(Known, item6.Key))
			{
				jsonObject6[item6.Key] = item6.Value?.DeepClone();
			}
		}
		truss.Extra = ((jsonObject6.Count > 0) ? jsonObject6 : null);
		return truss;
	}

	private static JsonArray Arr(Vec3 p)
	{
		return new JsonArray(new JsonNode[3]
		{
			JsonValue.Create(p.X),
			JsonValue.Create(p.Y),
			JsonValue.Create(p.Z)
		});
	}

	public static string ToJson(Truss t)
	{
		JsonObject jsonObject = new JsonObject
		{
			["app"] = "VakwerkFBD",
			["versie"] = "4.0.0-csharp",
			["dim"] = t.Dim,
			["titel"] = t.Title,
			["eenheid"] = t.ForceUnit
		};
		JsonObject jsonObject2 = new JsonObject();
		foreach (KeyValuePair<string, Vec3> node in t.Nodes)
		{
			jsonObject2[node.Key] = Arr(node.Value);
		}
		jsonObject["knopen"] = jsonObject2;
		JsonArray jsonArray = new JsonArray();
		foreach (Member member in t.Members)
		{
			jsonArray.Add(new JsonArray(new JsonNode[2]
			{
				JsonValue.Create(member.A),
				JsonValue.Create(member.B)
			}));
		}
		jsonObject["staven"] = jsonArray;
		JsonObject jsonObject3 = new JsonObject();
		foreach (KeyValuePair<string, string> item in t.SupportsByNode)
		{
			jsonObject3[item.Key] = item.Value;
		}
		jsonObject["opleggingen"] = jsonObject3;
		JsonObject jsonObject4 = new JsonObject();
		foreach (KeyValuePair<string, Vec3> load in t.Loads)
		{
			jsonObject4[load.Key] = Arr(load.Value);
		}
		jsonObject["belastingen"] = jsonObject4;
		JsonObject jsonObject5 = new JsonObject();
		foreach (KeyValuePair<Member, string> profile in t.Profiles)
		{
			jsonObject5[profile.Key.A + "|" + profile.Key.B] = profile.Value;
		}
		jsonObject["profielen"] = jsonObject5;
		if (t.Extra != null)
		{
			foreach (KeyValuePair<string, JsonNode> item2 in t.Extra)
			{
				jsonObject[item2.Key] = item2.Value?.DeepClone();
			}
		}
		if (t.Eisen != null)
		{
			jsonObject["projecteisen"] = JsonSerializer.SerializeToNode(t.Eisen);
		}
		return jsonObject.ToJsonString(new JsonSerializerOptions
		{
			WriteIndented = true,
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
	}
}
