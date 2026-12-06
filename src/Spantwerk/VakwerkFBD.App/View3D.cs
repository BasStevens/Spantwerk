using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Solver;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public class View3D
{
	private readonly ModelVisual3D _model = new ModelVisual3D();

	private readonly Border _legend = new Border
	{
		HorizontalAlignment = HorizontalAlignment.Left,
		VerticalAlignment = VerticalAlignment.Bottom,
		Margin = new Thickness(12.0),
		Background = Kleuren.B("#ffffff", 0.93),
		BorderBrush = Kleuren.B("#d9dee5"),
		BorderThickness = new Thickness(1.0),
		CornerRadius = new CornerRadius(8.0),
		Padding = new Thickness(10.0, 6.0, 10.0, 8.0),
		IsHitTestVisible = false
	};

	private bool _eersteKeer = true;

	public HelixViewport3D Viewport { get; }

	public Grid Root { get; } = new Grid();

	public bool ToonProfielen { get; set; } = true;

	public bool ShowEnvironment { get; set; } = true;

	public bool ShowDeformed { get; set; }

	public double DeformScale { get; set; }

	public double DeformPhase { get; set; } = 1.0;

	public ColorMode ColorBy { get; set; } = ColorMode.Utilisation;

	public Backdrop Backdrop { get; set; } = Backdrop.Workshop;

	public DesignResult? Design { get; set; }

	public Materiaal? StandaardMateriaal { get; set; }

	public bool ShowJoints { get; set; } = true;

	public ConnectionSettings Joints { get; set; } = new ConnectionSettings();

	public View3D()
	{
		Viewport = new HelixViewport3D
		{
			ShowCoordinateSystem = true,
			ShowViewCube = true,
			ZoomExtentsWhenLoaded = true,
			IsHeadLightEnabled = true,
			Background = Kleuren.Achtergrond,
			ZoomAroundMouseDownPoint = true,
			RotateAroundMouseDownPoint = true
		};
		Viewport.Children.Add(new DefaultLights());
		Viewport.Children.Add(_model);
		Root.Children.Add(Viewport);
		Root.Children.Add(_legend);
	}

	private static Color K(string hex)
	{
		return (Color)ColorConverter.ConvertFromString(hex);
	}

	private static (Vector3D p1, Vector3D p2) Frame(Vector3D e, int dim)
	{
		Vector3D vector3D;
		if (dim == 2)
		{
			vector3D = new Vector3D(0.0, 1.0, 0.0);
		}
		else
		{
			Vector3D vector = ((Math.Abs(e.Z) < 0.9) ? new Vector3D(0.0, 0.0, 1.0) : new Vector3D(1.0, 0.0, 0.0));
			vector3D = Vector3D.CrossProduct(e, vector);
			vector3D.Normalize();
		}
		Vector3D item = Vector3D.CrossProduct(vector3D, e);
		item.Normalize();
		return (p1: item, p2: vector3D);
	}

	internal static List<(double u0, double u1, double w0, double w1)> Platen(Profiel p)
	{
		double h = p.H;
		double b = p.B;
		double t = p.T;
		double num = 2.0;
		List<(double, double, double, double)> list = new List<(double, double, double, double)>();
		switch (p.Vorm)
		{
		case "koker":
			list.Add(((0.0 - h) / 2.0, (0.0 - h) / 2.0 + t, (0.0 - b) / 2.0, b / 2.0));
			list.Add((h / 2.0 - t, h / 2.0, (0.0 - b) / 2.0, b / 2.0));
			list.Add(((0.0 - h) / 2.0 + t, h / 2.0 - t, (0.0 - b) / 2.0, (0.0 - b) / 2.0 + t));
			list.Add(((0.0 - h) / 2.0 + t, h / 2.0 - t, b / 2.0 - t, b / 2.0));
			break;
		case "U":
		{
			double num11 = b / 2.0;
			double num12 = h / 2.0;
			(double, double, double, double)[] array = new (double, double, double, double)[3]
			{
				(0.0, t, 0.0, h),
				(t, b, 0.0, t),
				(t, b, h - t, h)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (num13, num14, num15, num16) = array[i];
				list.Add((num15 - num12, num16 - num12, num13 - num11, num14 - num11));
			}
			break;
		}
		case "hoek":
		{
			double num6 = h / 2.0;
			(double, double, double, double)[] array = new (double, double, double, double)[2]
			{
				(0.0, h, 0.0, t),
				(0.0, t, t, h)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (num7, num8, num9, num10) = array[i];
				list.Add((num9 - num6, num10 - num6, num7 - num6, num8 - num6));
			}
			break;
		}
		case "strip":
			list.Add(((0.0 - h) / 2.0, h / 2.0, (0.0 - t) / 2.0, t / 2.0));
			break;
		case "2L":
		{
			double num4 = h;
			double num5 = num4 / 2.0;
			list.Add((0.0 - num5, num5, (0.0 - num) / 2.0 - t, (0.0 - num) / 2.0));
			list.Add((0.0 - num5, 0.0 - num5 + t, (0.0 - num) / 2.0 - num4, (0.0 - num) / 2.0 - t));
			list.Add((0.0 - num5, num5, num / 2.0, num / 2.0 + t));
			list.Add((0.0 - num5, 0.0 - num5 + t, num / 2.0 + t, num / 2.0 + num4));
			break;
		}
		case "2U":
		{
			double num2 = (b - num) / 2.0;
			double num3 = h / 2.0;
			list.Add((0.0 - num3, num3, (0.0 - num) / 2.0 - t, (0.0 - num) / 2.0));
			list.Add((0.0 - num3, 0.0 - num3 + t, (0.0 - num) / 2.0 - num2, (0.0 - num) / 2.0 - t));
			list.Add((num3 - t, num3, (0.0 - num) / 2.0 - num2, (0.0 - num) / 2.0 - t));
			list.Add((0.0 - num3, num3, num / 2.0, num / 2.0 + t));
			list.Add((0.0 - num3, 0.0 - num3 + t, num / 2.0 + t, num / 2.0 + num2));
			list.Add((num3 - t, num3, num / 2.0 + t, num / 2.0 + num2));
			break;
		}
		}
		return list;
	}

	private static void Blok(MeshBuilder mb, Point3D a, Vector3D e, Vector3D p1, Vector3D p2, double L, double u0, double u1, double w0, double w1)
	{
		Point3D[] array = new Point3D[8]
		{
			Q(u0, w0, 0.0),
			Q(u1, w0, 0.0),
			Q(u1, w1, 0.0),
			Q(u0, w1, 0.0),
			Q(u0, w0, L),
			Q(u1, w0, L),
			Q(u1, w1, L),
			Q(u0, w1, L)
		};
		mb.AddQuad(array[0], array[3], array[2], array[1]);
		mb.AddQuad(array[4], array[5], array[6], array[7]);
		mb.AddQuad(array[0], array[1], array[5], array[4]);
		mb.AddQuad(array[1], array[2], array[6], array[5]);
		mb.AddQuad(array[2], array[3], array[7], array[6]);
		mb.AddQuad(array[3], array[0], array[4], array[7]);
		Point3D Q(double num, double num2, double z)
		{
			return a + p1 * num + p2 * num2 + e * z;
		}
	}

	private static void Doos(MeshBuilder mb, double x0, double x1, double y0, double y1, double z0, double z1)
	{
		mb.AddBox(new Point3D((x0 + x1) / 2.0, (y0 + y1) / 2.0, (z0 + z1) / 2.0), Math.Abs(x1 - x0), Math.Abs(y1 - y0), Math.Abs(z1 - z0));
	}

	private Brush Achtergrond()
	{
		switch (Backdrop)
		{
		case Backdrop.Quay:
		case Backdrop.Sky:
			return new LinearGradientBrush(K("#7fb5e8"), K("#eef6ff"), 90.0);
		case Backdrop.Greenhouse:
			return new LinearGradientBrush(K("#cfe6fb"), K("#eef8f0"), 90.0);
		case Backdrop.Workshop:
			return new LinearGradientBrush(K("#f4f1ec"), K("#dcd5ca"), 90.0);
		case Backdrop.Blueprint:
			return new SolidColorBrush(K("#0d3b66"));
		default:
			return new LinearGradientBrush(K("#fbfcfe"), K("#e3e9f1"), 90.0);
		}
	}

	public void Toon(Truss t, TrussResult? r, bool zoom = false)
	{
		Viewport.Background = Achtergrond();
		Model3DGroup model3DGroup = new Model3DGroup();
		Model3DGroup model3DGroup2 = new Model3DGroup();
		double num = t.ModelSize();
		double num2 = Math.Min(num * 0.008, 0.006);
		Dictionary<Color, MeshBuilder> bouwers = new Dictionary<Color, MeshBuilder>();
		double factor = 0.0;
		if (ShowDeformed)
		{
			Dictionary<string, Vec3> dictionary = r?.Displacements;
			if (dictionary != null && dictionary.Count > 0)
			{
				double num3 = dictionary.Values.Max((Vec3 v) => v.Length);
				factor = ((num3 < 1E-15) ? 0.0 : (((DeformScale > 0.0) ? DeformScale : (0.06 * num / num3)) * DeformPhase));
			}
		}
		double num4 = Math.Max(r?.MaxAbsForce ?? 1.0, 1E-09);
		Materiaal fallback = StandaardMateriaal ?? Materialen.Alle[0];
		foreach (Member m in t.Members)
		{
			Profiel profiel = (t.Profiles.TryGetValue(m, out string value) ? Profielen.Zoek(value) : null);
			Color c = ((Backdrop == Backdrop.Blueprint) ? K("#e8f1ff") : K("#34495e"));
			double? num5 = ((r != null && r.Forces.TryGetValue(m, out var value2)) ? new double?(value2) : ((double?)null));
			switch (ColorBy)
			{
			case ColorMode.Force:
				if (num5.HasValue)
				{
					double valueOrDefault2 = num5.GetValueOrDefault();
					c = Kleuren.Sample(Kleuren.ForceScale, valueOrDefault2 / num4);
				}
				break;
			case ColorMode.Utilisation:
			{
				MemberEval memberEval = Design?.Members.FirstOrDefault((MemberEval x) => x.Member == m);
				if ((object)memberEval != null && memberEval.HasProfile)
				{
					c = Kleuren.Sample(Kleuren.UtilScale, memberEval.Util);
				}
				else if (num5.HasValue)
				{
					double valueOrDefault = num5.GetValueOrDefault();
					c = Kleuren.Sample(Kleuren.UtilScale, Math.Abs(valueOrDefault) / num4);
				}
				break;
			}
			case ColorMode.Material:
				c = ((profiel == null) ? K("#8a96a3") : Kleuren.MetalColor(DesignCheck.MaterialOf(profiel, fallback)));
				break;
			}
			Point3D point3D = Pt(m.A);
			Point3D point3D2 = Pt(m.B);
			if (factor > 0.0)
			{
				Bouwer(K("#b0b8c2")).AddCylinder(P(m.A), P(m.B), num2 * 0.35, 6);
			}
			Profiel profiel2 = (ToonProfielen ? profiel : null);
			if (profiel2 == null)
			{
				Bouwer(c).AddCylinder(point3D, point3D2, num2, 10);
				continue;
			}
			Vector3D vector3D = point3D2 - point3D;
			double length = vector3D.Length;
			if (length < 1E-09)
			{
				continue;
			}
			Vector3D e = vector3D / length;
			(Vector3D p1, Vector3D p2) tuple = Frame(e, t.Dim);
			Vector3D item = tuple.p1;
			Vector3D item2 = tuple.p2;
			MeshBuilder meshBuilder = Bouwer(c);
			if (profiel2.Vorm == "buis")
			{
				meshBuilder.AddPipe(point3D, point3D2, Math.Max(profiel2.H - 2.0 * profiel2.T, 0.0) / 1000.0, profiel2.H / 1000.0, 20);
				continue;
			}
			foreach (var (num6, num7, num8, num9) in Platen(profiel2))
			{
				Blok(meshBuilder, point3D, e, item, item2, length, num6 / 1000.0, num7 / 1000.0, num8 / 1000.0, num9 / 1000.0);
			}
		}
		int num10;
		if (ToonProfielen)
		{
			num10 = ((t.Profiles.Count > 0) ? 1 : 0);
			if (num10 != 0 && ShowJoints)
			{
				Verbindingen(t, Pt, Bouwer, fallback);
			}
		}
		else
		{
			num10 = 0;
		}
		double radius = ((num10 != 0) ? Math.Max(num2 * 0.9, 0.003) : (num2 * 1.6));
		MeshBuilder meshBuilder2 = Bouwer(K("#dfe6ee"));
		foreach (string nodeName in t.NodeNames)
		{
			meshBuilder2.AddSphere(Pt(nodeName), radius, 10, 8);
		}
		MeshBuilder meshBuilder3 = Bouwer(K("#e74c3c"));
		foreach (KeyValuePair<string, string> item3 in t.SupportsByNode)
		{
			if (t.HasNode(item3.Key))
			{
				Point3D point3D3 = Pt(item3.Key);
				double num11 = Math.Min(num * 0.02, 0.025);
				meshBuilder3.AddCone(point3D3 - new Vector3D(0.0, 0.0, num11 * 2.0), new Vector3D(0.0, 0.0, 1.0), num11, 0.0, num11 * 2.0, baseCap: true, topCap: false, 12);
			}
		}
		if (t.Loads.Count > 0)
		{
			double val = t.Loads.Values.Max((Vec3 x) => x.Length);
			MeshBuilder meshBuilder4 = Bouwer(K("#ef6c00"));
			foreach (KeyValuePair<string, Vec3> load in t.Loads)
			{
				if (t.HasNode(load.Key) && !(load.Value.Length < 1E-12))
				{
					Point3D point3D4 = Pt(load.Key);
					Vec3 value3 = load.Value;
					Vector3D vector3D2 = ((t.Dim == 3) ? new Vector3D(value3.X, value3.Y, value3.Z) : new Vector3D(value3.X, 0.0, value3.Y)) * (Math.Min(num * 0.15, 0.18) / Math.Max(val, 1E-12));
					meshBuilder4.AddArrow(point3D4 - vector3D2, point3D4, Math.Max(num2 * 1.6, 0.006), 4.0, 12);
				}
			}
		}
		if (ShowEnvironment)
		{
			Requirements eisen = t.Eisen;
			if (eisen != null)
			{
				Omgeving(t, eisen, Bouwer, model3DGroup2);
			}
		}
		foreach (KeyValuePair<Color, MeshBuilder> item4 in bouwers)
		{
			Material material = MaterialHelper.CreateMaterial(item4.Key);
			GeometryModel3D value4 = new GeometryModel3D(item4.Value.ToMesh(freeze: true), material)
			{
				BackMaterial = material
			};
			model3DGroup.Children.Add(value4);
		}
		model3DGroup.Children.Add(model3DGroup2);
		if (model3DGroup.CanFreeze)
		{
			model3DGroup.Freeze();
		}
		_model.Content = model3DGroup;
		Legenda(r);
		if (zoom || _eersteKeer)
		{
			_eersteKeer = false;
			Viewport.ZoomExtents(200.0);
		}
		MeshBuilder Bouwer(Color key)
		{
			if (!bouwers.TryGetValue(key, out MeshBuilder value5))
			{
				value5 = new MeshBuilder(generateNormals: false, generateTexCoords: false);
				bouwers[key] = value5;
			}
			return value5;
		}
		Point3D P(string n)
		{
			Vec3 vec = t.P(n);
			if (t.Dim != 3)
			{
				return new Point3D(vec.X, 0.0, vec.Y);
			}
			return new Point3D(vec.X, vec.Y, vec.Z);
		}
		Point3D Pt(string n)
		{
			Vec3 vec = t.P(n);
			if (factor > 0.0)
			{
				Dictionary<string, Vec3> dictionary2 = r?.Displacements;
				if (dictionary2 != null && dictionary2.TryGetValue(n, out var value5))
				{
					vec += value5 * factor;
				}
			}
			if (t.Dim != 3)
			{
				return new Point3D(vec.X, 0.0, vec.Y);
			}
			return new Point3D(vec.X, vec.Y, vec.Z);
		}
	}

	private static (double dk, double k, double s, double m, double dw, double hw) Boutmaten(int d)
	{
		(double, double, double, double, int, double) tuple = d switch
		{
			3 => (5.5, 2.0, 5.5, 2.4, 7, 0.5), 
			4 => (7.0, 2.6, 7.0, 3.2, 9, 0.8), 
			5 => (8.5, 3.3, 8.0, 4.0, 10, 1.0), 
			6 => (10.0, 3.9, 10.0, 5.0, 12, 1.6), 
			_ => (1.6 * (double)d, 0.65 * (double)d, 1.6 * (double)d, 0.8 * (double)d, 2 * d, 0.16 * (double)d), 
		};
		return (dk: tuple.Item1, k: tuple.Item2, s: tuple.Item3, m: tuple.Item4, dw: tuple.Item5, hw: tuple.Item6);
	}

	private void Verbindingen(Truss t, Func<string, Point3D> pt, Func<Color, MeshBuilder> bouwer, Materiaal fallback)
	{
		ConnectionSettings joints = Joints;
		int num = Math.Max(3, joints.BoltDiameter);
		(double dk, double k, double s, double m, double dw, double hw) tuple = Boutmaten(num);
		double item = tuple.dk;
		double item2 = tuple.k;
		double item3 = tuple.s;
		double item4 = tuple.m;
		double item5 = tuple.dw;
		double item6 = tuple.hw;
		double num2 = (double)num + joints.HoleClearance;
		double num3 = Math.Max(2.2 * num2, 3.0 * (double)num);
		double num4 = Math.Max(joints.EndDistance, 1.2 * num2);
		double num5 = Math.Max(joints.GussetThickness, 0.5) / 1000.0;
		MeshBuilder meshBuilder = bouwer(K("#8c949c"));
		MeshBuilder meshBuilder2 = bouwer(K("#6f777f"));
		MeshBuilder meshBuilder3 = bouwer(K("#b3bac1"));
		Materiaal m = (from x in t.Members.Select((Member x) => DesignCheck.MaterialOf(DesignCheck.ProfileOf(t, x), fallback)).ToList()
			group x by x.IsAlu into g
			orderby g.Count() descending
			select g).FirstOrDefault()?.First() ?? fallback;
		MeshBuilder mb = bouwer(Kleuren.Darker(Kleuren.MetalColor(m), 0.85));
		HashSet<double> hashSet = ((t.Dim == 2) ? new HashSet<double> { 0.0 } : new HashSet<double>(t.Nodes.Select((KeyValuePair<string, Vec3> kv) => Math.Round(kv.Value.Y, 6))));
		foreach (string n in t.NodeNames)
		{
			Point3D point3D = pt(n);
			List<Member> list = t.Members.Where((Member x) => x.Has(n)).ToList();
			if (list.Count == 0)
			{
				continue;
			}
			double num6 = (8.0 + 2.5 * (double)list.Count) / 1000.0;
			List<Point3D> list2 = new List<Point3D>();
			Vector3D? vector3D = null;
			foreach (Member item8 in list)
			{
				Profiel profiel = DesignCheck.ProfileOf(t, item8);
				if (profiel == null)
				{
					continue;
				}
				Vector3D vector3D2 = pt(item8.Other(n)) - point3D;
				double length = vector3D2.Length;
				if (!(length < 1E-06))
				{
					vector3D2 /= length;
					Vector3D item7 = Frame(vector3D2, t.Dim).p2;
					bool flag = t.Dim == 2 || Math.Abs(vector3D2.Y) < 1E-06;
					Vector3D vector3D3 = (flag ? new Vector3D(0.0, 1.0, 0.0) : item7);
					vector3D3.Normalize();
					Vector3D.CrossProduct(vector3D3, vector3D2).Normalize();
					double num7 = ((profiel.Vorm == "strip") ? profiel.T : profiel.B) / 1000.0;
					double num8 = ((profiel.Vorm == "strip") ? profiel.H : profiel.H) / 1000.0;
					int num9 = Math.Max(1, joints.BoltsPerEnd);
					double num10 = num6 + (num4 + (double)(num9 - 1) * num3) / 1000.0;
					double num11 = length / 2.0 - 0.004;
					double num12 = ((num10 > num11) ? Math.Max(0.3, num11 / num10) : 1.0);
					double num13 = num7 / 2.0 + num5 / 2.0;
					for (int num14 = 0; num14 < num9; num14++)
					{
						double num15 = (num6 + (num4 + (double)num14 * num3) / 1000.0) * num12;
						Point3D point3D2 = point3D + vector3D2 * num15;
						Point3D point3D3 = point3D2 + vector3D3 * num13;
						Point3D point3D4 = point3D2 - vector3D3 * num13;
						meshBuilder.AddCylinder(point3D3, point3D4 - vector3D3 * ((item6 + item4 + 1.5) / 1000.0), (double)num / 1000.0, 10);
						meshBuilder3.AddCylinder(point3D3, point3D3 + vector3D3 * (item6 / 1000.0), item5 / 1000.0, 14);
						meshBuilder.AddCylinder(point3D3 + vector3D3 * (item6 / 1000.0), point3D3 + vector3D3 * ((item6 + item2) / 1000.0), item / 1000.0, 14);
						meshBuilder3.AddCylinder(point3D4, point3D4 - vector3D3 * (item6 / 1000.0), item5 / 1000.0, 14);
						meshBuilder2.AddCylinder(point3D4 - vector3D3 * (item6 / 1000.0), point3D4 - vector3D3 * ((item6 + item4) / 1000.0), item3 / Math.Cos(Math.PI / 6.0) / 1000.0, 6);
					}
					if (flag && hashSet.Contains(Math.Round((t.Dim == 2) ? 0.0 : t.P(n).Y, 6)))
					{
						double num16 = (num6 + (num4 + (double)(num9 - 1) * num3 + num4) / 1000.0) * num12;
						double num17 = Math.Max(num8 / 2.0, (item5 / 2.0 + 2.0) / 1000.0);
						Vector3D vector3D4 = Vector3D.CrossProduct(new Vector3D(0.0, 1.0, 0.0), vector3D2);
						vector3D4.Normalize();
						list2.Add(point3D + vector3D4 * num17);
						list2.Add(point3D - vector3D4 * num17);
						list2.Add(point3D + vector3D2 * num16 + vector3D4 * num17);
						list2.Add(point3D + vector3D2 * num16 - vector3D4 * num17);
						vector3D = new Vector3D(0.0, 1.0, 0.0);
					}
				}
			}
			int num18 = Enumerable.Count(list, (Member x) => t.Dim == 2 || Math.Abs(t.P(x.A).Y - t.P(x.B).Y) < 1E-06);
			if (vector3D.HasValue)
			{
				Vector3D valueOrDefault = vector3D.GetValueOrDefault();
				if (num18 >= 2 && list2.Count >= 6)
				{
					Knoopplaat(mb, list2, point3D, valueOrDefault, num5);
				}
			}
		}
	}

	private static void Knoopplaat(MeshBuilder mb, List<Point3D> pts, Point3D o, Vector3D n, double t)
	{
		Vector3D a = new Vector3D(1.0, 0.0, 0.0);
		Vector3D b = Vector3D.CrossProduct(n, a);
		b.Normalize();
		List<(double, double)> list = (from p in pts.Select((Point3D p) => (x: Vector3D.DotProduct(p - o, a), y: Vector3D.DotProduct(p - o, b))).Distinct()
			orderby p.x, p.y
			select p).ToList();
		if (list.Count < 3)
		{
			return;
		}
		List<(double, double)> list2 = new List<(double, double)>();
		foreach (var item in list)
		{
			while (list2.Count >= 2)
			{
				if (!(Kruis(list2[list2.Count - 2], list2[list2.Count - 1], item) <= 0.0))
				{
					break;
				}
				list2.RemoveAt(list2.Count - 1);
			}
			list2.Add(item);
		}
		int num = list2.Count + 1;
		for (int num2 = list.Count - 2; num2 >= 0; num2--)
		{
			(double, double) tuple = list[num2];
			while (list2.Count >= num)
			{
				if (!(Kruis(list2[list2.Count - 2], list2[list2.Count - 1], tuple) <= 0.0))
				{
					break;
				}
				list2.RemoveAt(list2.Count - 1);
			}
			list2.Add(tuple);
		}
		list2.RemoveAt(list2.Count - 1);
		if (list2.Count >= 3)
		{
			List<Point3D> list3 = list2.Select(((double x, double y) q) => P(q, t / 2.0)).ToList();
			List<Point3D> list4 = list2.Select(((double x, double y) q) => P(q, (0.0 - t) / 2.0)).ToList();
			for (int num3 = 1; num3 + 1 < list2.Count; num3++)
			{
				mb.AddTriangle(list3[0], list3[num3], list3[num3 + 1]);
				mb.AddTriangle(list4[0], list4[num3 + 1], list4[num3]);
			}
			for (int num4 = 0; num4 < list2.Count; num4++)
			{
				int index = (num4 + 1) % list2.Count;
				mb.AddQuad(list4[num4], list4[index], list3[index], list3[num4]);
			}
		}
		static double Kruis((double x, double y) tuple3, (double x, double y) tuple2, (double x, double y) tuple4)
		{
			return (tuple2.x - tuple3.x) * (tuple4.y - tuple3.y) - (tuple2.y - tuple3.y) * (tuple4.x - tuple3.x);
		}
		Point3D P((double x, double y) q, double z)
		{
			return o + a * q.x + b * q.y + n * z;
		}
	}

	private static void Omgeving(Truss t, Requirements e, Func<Color, MeshBuilder> bouwer, Model3DGroup doorzichtig)
	{
		double num = 0.0;
		double num2 = 0.0;
		if (t.Dim == 3 && t.NodeCount > 0)
		{
			(double x0, double x1, double y0, double y1, double z0, double z1) tuple = t.BBox();
			num = tuple.y0;
			num2 = tuple.y1;
		}
		double num3 = (num + num2) / 2.0;
		double diepte = e.Pallet.Diepte;
		double breedte = e.Pallet.Breedte;
		MeshBuilder mb = bouwer(K("#d8b26e"));
		for (int i = 0; i < 7; i++)
		{
			double num4 = num3 - diepte / 2.0 + (double)i * (diepte - 0.1) / 6.0;
			Doos(mb, 0.0, breedte, num4, num4 + 0.1, -0.034, -0.012);
		}
		MeshBuilder mb2 = bouwer(K("#b48a45"));
		double[] array = new double[3]
		{
			num3 - diepte / 2.0,
			num3 - 0.05,
			num3 + diepte / 2.0 - 0.1
		};
		foreach (double num5 in array)
		{
			Doos(mb2, 0.0, breedte, num5, num5 + 0.1, -0.12, -0.034);
		}
		MeshBuilder mb3 = bouwer(K("#8e9aa6"));
		MeshBuilder meshBuilder = bouwer(K("#3a434c"));
		foreach (BasePlate item5 in e.Grondplaten)
		{
			double num6 = Math.Min(num3 - 0.125, num - 0.04);
			double num7 = Math.Max(num3 + 0.125, num2 + 0.04);
			Doos(mb3, item5.X0, item5.X1, num6, num7, -0.012, -0.004);
			if (item5.X1 - item5.X0 < 0.05)
			{
				continue;
			}
			array = new double[2]
			{
				item5.X0 + 0.025,
				item5.X1 - 0.025
			};
			foreach (double x in array)
			{
				double[] array2 = new double[2]
				{
					num6 + 0.025,
					num7 - 0.025
				};
				foreach (double y in array2)
				{
					meshBuilder.AddCylinder(new Point3D(x, y, -0.004), new Point3D(x, y, 0.004), 0.009, 6);
					meshBuilder.AddCylinder(new Point3D(x, y, 0.004), new Point3D(x, y, 0.012), 0.0045, 10);
				}
			}
		}
		double num8 = Math.Min(num3 - diepte / 2.0, num);
		double num9 = Math.Max(num3 + diepte / 2.0, num2);
		foreach (FreeSpace vrijeRuimte in e.VrijeRuimtes)
		{
			bool flag = vrijeRuimte.Y1 <= 1E-09;
			MeshBuilder meshBuilder2 = new MeshBuilder(generateNormals: false, generateTexCoords: false);
			Doos(meshBuilder2, vrijeRuimte.X0, vrijeRuimte.X1, num8, num9, flag ? (-0.14) : Math.Max(vrijeRuimte.Y0, 0.0), flag ? (-0.125) : vrijeRuimte.Y1);
			Material material = MaterialHelper.CreateMaterial(flag ? Color.FromArgb(150, 63, 136, 197) : Color.FromArgb(55, 46, 134, 222));
			doorzichtig.Children.Add(new GeometryModel3D(meshBuilder2.ToMesh(freeze: true), material)
			{
				BackMaterial = material
			});
			if (flag)
			{
				continue;
			}
			MeshBuilder meshBuilder3 = new MeshBuilder(generateNormals: false, generateTexCoords: false);
			(double, double, double, double)[] array3 = new (double, double, double, double)[3]
			{
				(vrijeRuimte.X0, vrijeRuimte.Y0, vrijeRuimte.X0, vrijeRuimte.Y1),
				(vrijeRuimte.X1, vrijeRuimte.Y0, vrijeRuimte.X1, vrijeRuimte.Y1),
				(vrijeRuimte.X0, vrijeRuimte.Y1, vrijeRuimte.X1, vrijeRuimte.Y1)
			};
			for (int j = 0; j < array3.Length; j++)
			{
				(double, double, double, double) tuple2 = array3[j];
				double item = tuple2.Item1;
				double item2 = tuple2.Item2;
				double item3 = tuple2.Item3;
				double item4 = tuple2.Item4;
				array = new double[2] { num8, num9 };
				foreach (double y2 in array)
				{
					meshBuilder3.AddCylinder(new Point3D(item, y2, item2), new Point3D(item3, y2, item4), 0.002, 6);
				}
			}
			doorzichtig.Children.Add(new GeometryModel3D(meshBuilder3.ToMesh(freeze: true), MaterialHelper.CreateMaterial(K("#2e86de"))));
		}
		foreach (CircleSpace cirkel in e.Cirkels)
		{
			MeshBuilder meshBuilder4 = new MeshBuilder(generateNormals: false, generateTexCoords: false);
			meshBuilder4.AddCylinder(new Point3D(cirkel.X, num3 - 0.125, cirkel.Y), new Point3D(cirkel.X, num3 + 0.125, cirkel.Y), cirkel.D, 36);
			Material material2 = MaterialHelper.CreateMaterial(Color.FromArgb(120, 230, 126, 34));
			doorzichtig.Children.Add(new GeometryModel3D(meshBuilder4.ToMesh(freeze: true), material2)
			{
				BackMaterial = material2
			});
		}
	}

	private void Legenda(TrussResult? r)
	{
		if (r == null && ColorBy != ColorMode.Material)
		{
			_legend.Visibility = Visibility.Collapsed;
			return;
		}
		StackPanel stackPanel = new StackPanel();
		Kleuren.Stop[] array = null;
		string text = "";
		string text2 = "";
		bool flag = Design != null && Design.Members.Any((MemberEval x) => x.HasProfile);
		string text3;
		switch (ColorBy)
		{
		case ColorMode.Utilisation:
			text3 = (flag ? $"Utilisation (× safety factor {Design.Settings.SafetyFactor:0.##})" : "Relative load |N| / |N|max");
			array = Kleuren.UtilScale;
			text = "0 %";
			text2 = "100 %   >";
			break;
		case ColorMode.Force:
			text3 = "Axial force: blue = compression, red = tension";
			array = Kleuren.ForceScale;
			text = $"-{r?.MaxAbsForce:0.00} kN";
			text2 = $"+{r?.MaxAbsForce:0.00} kN";
			break;
		case ColorMode.Material:
			text3 = "Material";
			break;
		default:
			_legend.Visibility = Visibility.Collapsed;
			return;
		}
		stackPanel.Children.Add(new TextBlock
		{
			Text = text3,
			FontWeight = FontWeights.SemiBold,
			FontSize = 11.5,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		});
		if (array != null)
		{
			stackPanel.Children.Add(new Border
			{
				Width = 240.0,
				Height = 12.0,
				CornerRadius = new CornerRadius(3.0),
				Background = Kleuren.Gradient(array),
				BorderBrush = Kleuren.B("#9aa5b1"),
				BorderThickness = new Thickness(0.8)
			});
			Grid grid = new Grid();
			grid.Children.Add(new TextBlock
			{
				Text = text,
				FontSize = 10.0,
				Foreground = Kleuren.TekstZacht
			});
			grid.Children.Add(new TextBlock
			{
				Text = text2,
				FontSize = 10.0,
				Foreground = Kleuren.TekstZacht,
				HorizontalAlignment = HorizontalAlignment.Right
			});
			stackPanel.Children.Add(grid);
		}
		else
		{
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			(string, string)[] array2 = new (string, string)[3]
			{
				("#2f6db5", "Steel"),
				("#aab6c3", "Aluminium"),
				("#8a96a3", "No profile")
			};
			for (int num = 0; num < array2.Length; num++)
			{
				var (hex, text4) = array2[num];
				stackPanel2.Children.Add(new Border
				{
					Width = 22.0,
					Height = 11.0,
					Background = Kleuren.B(hex),
					Margin = new Thickness(0.0, 0.0, 5.0, 0.0),
					CornerRadius = new CornerRadius(2.0)
				});
				stackPanel2.Children.Add(new TextBlock
				{
					Text = text4,
					FontSize = 11.0,
					Margin = new Thickness(0.0, 0.0, 12.0, 0.0)
				});
			}
			stackPanel.Children.Add(stackPanel2);
		}
		if (ShowDeformed)
		{
			Dictionary<string, Vec3> dictionary = r?.Displacements;
			if (dictionary != null && dictionary.Count > 0)
			{
				stackPanel.Children.Add(new TextBlock
				{
					Text = $"Deformed shape shown (max. {dictionary.Values.Max((Vec3 v) => v.Length) * 1000.0:0.00} mm, grey = undeformed)",
					FontSize = 10.5,
					Foreground = Kleuren.TekstZacht,
					Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
				});
			}
		}
		_legend.Child = stackPanel;
		_legend.Visibility = Visibility.Visible;
	}

	public void ZoomPassend()
	{
		Viewport.ZoomExtents(200.0);
	}
}
