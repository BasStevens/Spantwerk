using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using VakwerkFBD.Core.Project;

namespace VakwerkFBD.Core.Model;

public class Truss
{
	public const double Tol = 1E-09;

	private readonly List<string> _order = new List<string>();

	private readonly Dictionary<string, Vec3> _nodes = new Dictionary<string, Vec3>();

	public int Dim { get; set; }

	public string Title { get; set; } = "Vakwerk";

	public string ForceUnit { get; set; } = "kN";

	public List<Member> Members { get; } = new List<Member>();

	public Dictionary<string, string> SupportsByNode { get; } = new Dictionary<string, string>();

	public Dictionary<string, Vec3> Loads { get; } = new Dictionary<string, Vec3>();

	public Dictionary<Member, string> Profiles { get; } = new Dictionary<Member, string>();

	public Requirements? Eisen { get; set; }

	public JsonObject? Extra { get; set; }

	public IReadOnlyList<string> NodeNames => _order;

	public int NodeCount => _order.Count;

	public IEnumerable<KeyValuePair<string, Vec3>> Nodes => _order.Select((string n) => new KeyValuePair<string, Vec3>(n, _nodes[n]));

	public int ReactionCount => SupportsByNode.Values.Sum((string t) => Supports.Directions(Dim, t).Length);

	public Truss(int dim = 2)
	{
		Dim = dim;
	}

	public bool HasNode(string n)
	{
		return _nodes.ContainsKey(n);
	}

	public Vec3 P(string n)
	{
		return _nodes[n];
	}

	public void AddNode(string name, double x, double y, double z = 0.0)
	{
		if (!_nodes.ContainsKey(name))
		{
			_order.Add(name);
		}
		_nodes[name] = new Vec3(x, y, z);
	}

	public void MoveNode(string name, Vec3 p)
	{
		if (_nodes.ContainsKey(name))
		{
			_nodes[name] = p;
		}
	}

	public void RemoveNode(string name)
	{
		if (!_nodes.Remove(name))
		{
			return;
		}
		_order.Remove(name);
		SupportsByNode.Remove(name);
		Loads.Remove(name);
		foreach (Member item in Members.Where((Member m) => m.Has(name)).ToList())
		{
			RemoveMember(item);
		}
	}

	public string NewNodeName(string prefix = "N")
	{
		int num = 1;
		while (_nodes.ContainsKey(prefix + num))
		{
			num++;
		}
		return prefix + num;
	}

	public double Length(string a, string b)
	{
		return (P(b) - P(a)).Length;
	}

	public double Length(Member m)
	{
		return Length(m.A, m.B);
	}

	public Vec3 Unit(string from, string to)
	{
		return (P(to) - P(from)).Normalized();
	}

	public bool AddMember(string a, string b)
	{
		if (a == b || !HasNode(a) || !HasNode(b))
		{
			return false;
		}
		if (FindMember(a, b).HasValue)
		{
			return false;
		}
		if (Length(a, b) < 1E-09)
		{
			return false;
		}
		Members.Add(new Member(a, b));
		return true;
	}

	public Member? FindMember(string a, string b)
	{
		foreach (Member member in Members)
		{
			if ((member.A == a && member.B == b) || (member.A == b && member.B == a))
			{
				return member;
			}
		}
		return null;
	}

	public void RemoveMember(Member m)
	{
		Member? member = FindMember(m.A, m.B);
		if (member.HasValue)
		{
			Members.Remove(member.Value);
			Profiles.Remove(member.Value);
		}
	}

	public void AddSupport(string name, string type)
	{
		if (HasNode(name) && Supports.Table(Dim).ContainsKey(type))
		{
			SupportsByNode[name] = type;
		}
	}

	public void AddLoad(string name, double fx = 0.0, double fy = 0.0, double fz = 0.0)
	{
		if (HasNode(name))
		{
			if (Math.Abs(fx) < 1E-09 && Math.Abs(fy) < 1E-09 && Math.Abs(fz) < 1E-09)
			{
				Loads.Remove(name);
			}
			else
			{
				Loads[name] = new Vec3(fx, fy, fz);
			}
		}
	}

	public Determinacy GetDeterminacy()
	{
		int count = Members.Count;
		int reactionCount = ReactionCount;
		int nodeCount = NodeCount;
		int num = Dim * nodeCount;
		int num2 = count + reactionCount - num;
		string text;
		if (nodeCount != 0)
		{
			if (num2 < 0)
			{
				text = $"MECHANISM (under-determined), {-num2} unknown(s) short";
			}
			else
			{
				text = ((num2 == 0) ? "Statically determinate" : $"Statically INdeterminate, degree {num2}");
			}
		}
		else
		{
			text = "Empty model";
		}
		return new Determinacy(count, reactionCount, nodeCount, num, num2, text);
	}

	public (double x0, double x1, double y0, double y1, double z0, double z1) BBox()
	{
		if (NodeCount == 0)
		{
			return (x0: 0.0, x1: 1.0, y0: 0.0, y1: 1.0, z0: 0.0, z1: 1.0);
		}
		List<Vec3> source = _order.Select((string n) => _nodes[n]).ToList();
		return (x0: source.Min((Vec3 p) => p.X), x1: source.Max((Vec3 p) => p.X), y0: source.Min((Vec3 p) => p.Y), y1: source.Max((Vec3 p) => p.Y), z0: source.Min((Vec3 p) => p.Z), z1: source.Max((Vec3 p) => p.Z));
	}

	public double ModelSize()
	{
		(double, double, double, double, double, double) tuple = BBox();
		return Math.Max(Math.Max(tuple.Item2 - tuple.Item1, tuple.Item4 - tuple.Item3), Math.Max(tuple.Item6 - tuple.Item5, 1.0));
	}

	public List<string> Validate()
	{
		List<string> list = new List<string>();
		foreach (IGrouping<(double, double, double), string> item in from n in _order
			group n by (Math.Round(_nodes[n].X, 6), Math.Round(_nodes[n].Y, 6), Math.Round(_nodes[n].Z, 6)) into g
			where g.Count() > 1
			select g)
		{
			list.Add("Nodes " + string.Join(", ", item) + " are at the same position");
		}
		HashSet<string> verbonden = new HashSet<string>(Members.SelectMany((Member m) => new string[2] { m.A, m.B }));
		List<string> list2 = _order.Where((string n) => !verbonden.Contains(n)).ToList();
		if (list2.Count > 0)
		{
			list.Add("Loose node(s) without a member: " + string.Join(", ", list2.OrderBy((string x) => x)));
		}
		if (SupportsByNode.Count == 0)
		{
			list.Add("No supports defined");
		}
		if (Loads.Count == 0)
		{
			list.Add("No loads defined (all member forces will be 0)");
		}
		return list;
	}

	public void RenameNodes(IReadOnlyDictionary<string, string> map)
	{
		List<string> list = _order.Select(R).ToList();
		if (list.Distinct().Count() != list.Count)
		{
			throw new ArgumentException("Renaming would create duplicate node names.");
		}
		Dictionary<string, Vec3> dictionary = _order.ToDictionary((string n) => R(n), (string n) => _nodes[n]);
		_order.Clear();
		_order.AddRange(list);
		_nodes.Clear();
		foreach (KeyValuePair<string, Vec3> item in dictionary)
		{
			_nodes[item.Key] = item.Value;
		}
		List<Member> collection = Members.Select((Member m) => new Member(R(m.A), R(m.B))).ToList();
		Dictionary<Member, string> dictionary2 = Profiles.ToDictionary((KeyValuePair<Member, string> kv) => new Member(R(kv.Key.A), R(kv.Key.B)), (KeyValuePair<Member, string> kv) => kv.Value);
		Members.Clear();
		Members.AddRange(collection);
		Profiles.Clear();
		foreach (KeyValuePair<Member, string> item2 in dictionary2)
		{
			Profiles[item2.Key] = item2.Value;
		}
		Dictionary<string, string> dictionary3 = SupportsByNode.ToDictionary((KeyValuePair<string, string> kv) => R(kv.Key), (KeyValuePair<string, string> kv) => kv.Value);
		SupportsByNode.Clear();
		foreach (KeyValuePair<string, string> item3 in dictionary3)
		{
			SupportsByNode[item3.Key] = item3.Value;
		}
		Dictionary<string, Vec3> dictionary4 = Loads.ToDictionary((KeyValuePair<string, Vec3> kv) => R(kv.Key), (KeyValuePair<string, Vec3> kv) => kv.Value);
		Loads.Clear();
		foreach (KeyValuePair<string, Vec3> item4 in dictionary4)
		{
			Loads[item4.Key] = item4.Value;
		}
		string R(string n)
		{
			if (!map.TryGetValue(n, out string value))
			{
				return n;
			}
			return value;
		}
	}

	public Truss Clone()
	{
		Truss truss = new Truss(Dim)
		{
			Title = Title,
			ForceUnit = ForceUnit,
			Eisen = Eisen?.Clone(),
			Extra = (JsonObject)(Extra?.DeepClone())
		};
		foreach (string item in _order)
		{
			truss.AddNode(item, _nodes[item].X, _nodes[item].Y, _nodes[item].Z);
		}
		truss.Members.AddRange(Members);
		foreach (KeyValuePair<string, string> item2 in SupportsByNode)
		{
			truss.SupportsByNode[item2.Key] = item2.Value;
		}
		foreach (KeyValuePair<string, Vec3> load in Loads)
		{
			truss.Loads[load.Key] = load.Value;
		}
		foreach (KeyValuePair<Member, string> profile in Profiles)
		{
			truss.Profiles[profile.Key] = profile.Value;
		}
		return truss;
	}
}
