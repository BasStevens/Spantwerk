using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VakwerkFBD.Core.Design;
using VakwerkFBD.Core.Model;
using VakwerkFBD.Core.Project;
using VakwerkFBD.Core.Solver;
using VakwerkFBD.Core.Sterkte;

namespace VakwerkFBD.App;

public class TrussCanvas2D : FrameworkElement
{
	private double _scale = 200.0;

	private Point _origin = new Point(60.0, 400.0);

	private Point _cursor;

	private Point? _panStart;

	private Point _panOrigin;

	private bool _dragging;

	private bool _dragChanged;

	private bool _dragOnAxis;

	private string? _dragMirror;

	private bool _fitPending = true;

	private double _dpi = 1.0;

	private double? _guideX;

	private double? _guideY;

	public Truss Truss { get; set; } = new Truss();

	public TrussResult? Result { get; set; }

	public DesignResult? Design { get; set; }

	public IReadOnlyDictionary<Member, string>? Labels { get; set; }

	public Materiaal? DefaultMaterial { get; set; }

	public EditMode Mode { get; set; }

	public ColorMode ColorBy { get; set; } = ColorMode.Utilisation;

	public Backdrop Backdrop { get; set; } = Backdrop.Workshop;

	public ImageSource? BackdropImage { get; set; }

	public Rect BackdropRect { get; set; } = new Rect(0.0, -0.1, 1.2, 1.4);

	public bool ToonLabels { get; set; } = true;

	public bool ToonKrachten { get; set; } = true;

	public bool ToonEisen { get; set; } = true;

	public bool ShowMemberNames { get; set; } = true;

	public bool ShowProfiles { get; set; } = true;

	public bool ShowDeformed { get; set; }

	public double DeformScale { get; set; }

	public double DeformPhase { get; set; } = 1.0;

	public bool Symmetry { get; set; }

	public double? SymmetryX { get; set; }

	public bool AutoConnect { get; set; }

	public double? SnapStep { get; set; }

	public bool ReadOnly { get; set; }

	public string? SelectedNode { get; private set; }

	public Member? SelectedMember { get; private set; }

	public string? PendingNode { get; private set; }

	public string Hint { get; set; } = "";

	private bool Dark => Backdrop == Backdrop.Blueprint;

	public double Axis
	{
		get
		{
			double? symmetryX = SymmetryX;
			if (symmetryX.HasValue)
			{
				return symmetryX.GetValueOrDefault();
			}
			Requirements eisen = Truss.Eisen;
			if (eisen != null)
			{
				return (eisen.Bouwruimte.X0 + eisen.Bouwruimte.X1) / 2.0;
			}
			if (Truss.NodeCount > 0)
			{
				(double, double, double, double, double, double) tuple = Truss.BBox();
				return (tuple.Item1 + tuple.Item2) / 2.0;
			}
			return 1.0;
		}
	}

	private double DeformFactor
	{
		get
		{
			if (ShowDeformed)
			{
				Dictionary<string, Vec3> dictionary = Result?.Displacements;
				if (dictionary != null && dictionary.Count > 0)
				{
					if (DeformScale > 0.0)
					{
						return DeformScale * DeformPhase;
					}
					double num = dictionary.Values.Max((Vec3 v) => v.Length);
					if (!(num < 1E-15))
					{
						return 0.06 * Truss.ModelSize() / num * DeformPhase;
					}
					return 0.0;
				}
			}
			return 0.0;
		}
	}

	private double SnapSize => SnapStep ?? (GridStep() / 5.0);

	private Rect Scherm => new Rect(0.0, 0.0, ActualWidth, ActualHeight);

	private double Vloer
	{
		get
		{
			if (Truss.Eisen == null)
			{
				return 0.0;
			}
			return -0.06;
		}
	}

	private bool UtilFromDesign
	{
		get
		{
			if (Design != null)
			{
				return Design.Members.Any((MemberEval x) => x.HasProfile);
			}
			return false;
		}
	}

	public event Action? BeforeChange;

	public event Action<string>? Changed;

	public event Action<string>? SupportRequested;

	public event Action<string>? LoadRequested;

	public event Action<string>? StatusText;

	public event Action? SelectionChanged;

	public TrussCanvas2D()
	{
		Focusable = true;
		ClipToBounds = true;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
			if (_fitPending)
			{
				FitView();
			}
		};
		SizeChanged += (object _, SizeChangedEventArgs _) =>
		{
			if (_fitPending)
			{
				FitView();
			}
			else
			{
				InvalidateVisual();
			}
		};
	}

	private Point ToScreen(double x, double y)
	{
		return new Point(_origin.X + x * _scale, _origin.Y - y * _scale);
	}

	private Point ToScreen(Vec3 p)
	{
		return ToScreen(p.X, p.Y);
	}

	private Point ToWorld(Point s)
	{
		return new Point((s.X - _origin.X) / _scale, (_origin.Y - s.Y) / _scale);
	}

	private Vec3 Pos(string n)
	{
		Vec3 vec = Truss.P(n);
		double deformFactor = DeformFactor;
		if (deformFactor > 0.0)
		{
			Dictionary<string, Vec3> dictionary = Result?.Displacements;
			if (dictionary != null && dictionary.TryGetValue(n, out var value))
			{
				return vec + value * deformFactor;
			}
		}
		return vec;
	}

	public void FitView()
	{
		if (ActualWidth < 10.0 || ActualHeight < 10.0)
		{
			_fitPending = true;
			return;
		}
		_fitPending = false;
		double num;
		double num2;
		double num3;
		double num4;
		if (Truss.NodeCount > 0)
		{
			(double x0, double x1, double y0, double y1, double z0, double z1) tuple = Truss.BBox();
			double item = tuple.x0;
			double item2 = tuple.x1;
			double item3 = tuple.y0;
			num = tuple.y1;
			num2 = item3;
			num3 = item2;
			num4 = item;
		}
		else
		{
			num = 1.0;
			num2 = 0.0;
			num3 = 2.0;
			num4 = 0.0;
		}
		if (ToonEisen)
		{
			Requirements eisen = Truss.Eisen;
			if (eisen != null)
			{
				num4 = Math.Min(num4, Math.Min(eisen.Bouwruimte.X0, 0.0));
				num3 = Math.Max(num3, Math.Max(eisen.Bouwruimte.X1, eisen.Pallet.Breedte));
				num2 = Math.Min(num2, -0.08);
				num = Math.Max(num, eisen.Bouwruimte.YMax);
			}
		}
		double num5 = Math.Max(num3 - num4, 0.001);
		double num6 = Math.Max(num - num2, 0.001);
		double num7 = 70.0;
		_scale = Math.Min((ActualWidth - 2.0 * num7) / num5, (ActualHeight - 2.0 * num7) / num6);
		if (_scale <= 0.0 || double.IsNaN(_scale))
		{
			_scale = 100.0;
		}
		_origin = new Point(ActualWidth / 2.0 - (num4 + num5 / 2.0) * _scale, ActualHeight / 2.0 + (num2 + num6 / 2.0) * _scale);
		InvalidateVisual();
	}

	public void Zoom(double f, Point? rond = null)
	{
		Point s = rond ?? new Point(ActualWidth / 2.0, ActualHeight / 2.0);
		Point point = ToWorld(s);
		_scale = Math.Clamp(_scale * f, 0.5, 1000000.0);
		_origin = new Point(s.X - point.X * _scale, s.Y + point.Y * _scale);
		InvalidateVisual();
	}

	private double GridStep()
	{
		double num = 70.0 / _scale;
		double num2 = Math.Pow(10.0, Math.Floor(Math.Log10(num)));
		double[] array = new double[4] { 1.0, 2.0, 5.0, 10.0 };
		foreach (double num3 in array)
		{
			if (num2 * num3 >= num)
			{
				return num2 * num3;
			}
		}
		return num2 * 10.0;
	}

	private Point Snap(Point w, string? exclude = null)
	{
		_guideX = (_guideY = null);
		string text = NodeAt(ToScreen(w.X, w.Y));
		if (text != null && text != exclude)
		{
			Vec3 vec = Truss.P(text);
			return new Point(vec.X, vec.Y);
		}
		double snapSize = SnapSize;
		Point result = new Point(Math.Round(w.X / snapSize) * snapSize, Math.Round(w.Y / snapSize) * snapSize);
		double num2;
		double num = (num2 = 7.0 / _scale);
		foreach (KeyValuePair<string, Vec3> node in Truss.Nodes)
		{
			if (!(node.Key == exclude) && !(node.Key == _dragMirror))
			{
				if (Math.Abs(node.Value.X - w.X) < num2)
				{
					num2 = Math.Abs(node.Value.X - w.X);
					_guideX = node.Value.X;
				}
				if (Math.Abs(node.Value.Y - w.Y) < num)
				{
					num = Math.Abs(node.Value.Y - w.Y);
					_guideY = node.Value.Y;
				}
			}
		}
		if (Symmetry && Math.Abs(Axis - w.X) < num2)
		{
			_guideX = Axis;
		}
		double? guideX = _guideX;
		if (guideX.HasValue)
		{
			double valueOrDefault = guideX.GetValueOrDefault();
			result.X = valueOrDefault;
		}
		guideX = _guideY;
		if (guideX.HasValue)
		{
			double valueOrDefault2 = guideX.GetValueOrDefault();
			result.Y = valueOrDefault2;
		}
		return result;
	}

	private string? NodeAt(Point scherm, double straal = 10.0)
	{
		string result = null;
		double num = straal * straal;
		foreach (string nodeName in Truss.NodeNames)
		{
			Point point = ToScreen(Pos(nodeName));
			double num2 = (point.X - scherm.X) * (point.X - scherm.X) + (point.Y - scherm.Y) * (point.Y - scherm.Y);
			if (num2 <= num)
			{
				num = num2;
				result = nodeName;
			}
		}
		return result;
	}

	private Member? MemberAt(Point scherm, double straal = 6.0)
	{
		Member? result = null;
		double num = straal;
		foreach (Member member in Truss.Members)
		{
			Point point = ToScreen(Pos(member.A));
			Point point2 = ToScreen(Pos(member.B));
			double num2 = Requirements.SegmentPointDistance((x: point.X, y: point.Y), (x: point2.X, y: point2.Y), (x: scherm.X, y: scherm.Y));
			if (num2 <= num)
			{
				num = num2;
				result = member;
			}
		}
		return result;
	}

	public bool OnAxis(double x)
	{
		return Math.Abs(x - Axis) < 1E-06;
	}

	private double Mir(double x)
	{
		return 2.0 * Axis - x;
	}

	public string? NodeAtWorld(double x, double y, double tol = 1E-06)
	{
		foreach (KeyValuePair<string, Vec3> node in Truss.Nodes)
		{
			if (Math.Abs(node.Value.X - x) < tol && Math.Abs(node.Value.Y - y) < tol)
			{
				return node.Key;
			}
		}
		return null;
	}

	public string? MirrorOf(string n)
	{
		Vec3 vec = Truss.P(n);
		if (!OnAxis(vec.X))
		{
			return NodeAtWorld(Mir(vec.X), vec.Y);
		}
		return n;
	}

	private string EnsureMirrorNode(string n)
	{
		Vec3 vec = Truss.P(n);
		if (OnAxis(vec.X))
		{
			return n;
		}
		string text = NodeAtWorld(Mir(vec.X), vec.Y);
		if (text != null)
		{
			return text;
		}
		string text2 = Truss.NewNodeName();
		Truss.AddNode(text2, Mir(vec.X), vec.Y);
		return text2;
	}

	private void AutoConnectNode(string n)
	{
		foreach (string item in (from o in Truss.NodeNames
			where o != n
			orderby Truss.Length(n, o)
			select o).Take(6).ToList())
		{
			if (Enumerable.Count(Truss.Members, (Member m) => m.Has(n)) >= 2)
			{
				break;
			}
			if (AutoMembers.Allowed(Truss, n, item))
			{
				Truss.AddMember(n, item);
			}
		}
	}

	public void ClearSelection()
	{
		SelectedNode = null;
		SelectedMember = null;
		PendingNode = null;
		SelectionChanged?.Invoke();
		InvalidateVisual();
	}

	public void SelectNode(string? n)
	{
		SelectedNode = n;
		SelectedMember = null;
		SelectionChanged?.Invoke();
		InvalidateVisual();
	}

	public void SelectMember(Member? m)
	{
		SelectedNode = null;
		SelectedMember = m;
		SelectionChanged?.Invoke();
		InvalidateVisual();
	}

	protected override void OnMouseWheel(MouseWheelEventArgs e)
	{
		Zoom((e.Delta > 0) ? 1.15 : 0.8695652173913044, e.GetPosition(this));
		e.Handled = true;
	}

	private static string Mm(double m)
	{
		return (m * 1000.0).ToString("0.#", CultureInfo.InvariantCulture);
	}

	private Point AngleSnap(Point from, Point to)
	{
		double num = to.X - from.X;
		double num2 = to.Y - from.Y;
		double num3 = Math.Sqrt(num * num + num2 * num2);
		if (num3 < 1E-12)
		{
			return to;
		}
		double num4 = Math.Round(Math.Atan2(num2, num) / (Math.PI / 12.0)) * (Math.PI / 12.0);
		double snapSize = SnapSize;
		num3 = Math.Max(snapSize, Math.Round(num3 / snapSize) * snapSize);
		return new Point(from.X + num3 * Math.Cos(num4), from.Y + num3 * Math.Sin(num4));
	}

	private Point Target(Point world)
	{
		Point result = Snap(world);
		if (PendingNode != null && Truss.HasNode(PendingNode) && (Keyboard.Modifiers & ModifierKeys.Shift) != 0 && NodeAt(ToScreen(world.X, world.Y)) == null)
		{
			Vec3 vec = Truss.P(PendingNode);
			result = AngleSnap(new Point(vec.X, vec.Y), world);
			_guideX = (_guideY = null);
		}
		return result;
	}

	protected override void OnMouseDown(MouseButtonEventArgs e)
	{
		Focus();
		Point position = e.GetPosition(this);
		if (e.ChangedButton == MouseButton.Right || e.ChangedButton == MouseButton.Middle)
		{
			_panStart = position;
			_panOrigin = _origin;
			CaptureMouse();
		}
		else
		{
			if (e.ChangedButton != MouseButton.Left)
			{
				return;
			}
			Point point = Target(ToWorld(position));
			string text = NodeAt(position);
			switch ((!ReadOnly) ? Mode : EditMode.Select)
			{
			case EditMode.Select:
				if (text != null)
				{
					SelectNode(text);
					if (!ReadOnly && !ShowDeformed)
					{
						_dragging = true;
						_dragChanged = false;
						_dragMirror = (Symmetry ? MirrorOf(text) : null);
						if (_dragMirror == text)
						{
							_dragMirror = null;
						}
						_dragOnAxis = Symmetry && OnAxis(Truss.P(text).X);
						CaptureMouse();
					}
				}
				else
				{
					SelectMember(MemberAt(position));
				}
				break;
			case EditMode.Node:
			{
				if (text != null)
				{
					break;
				}
				BeforeChange?.Invoke();
				string text8 = Truss.NewNodeName();
				Truss.AddNode(text8, point.X, point.Y);
				string value2 = "";
				if (Symmetry && !OnAxis(point.X))
				{
					string text9 = EnsureMirrorNode(text8);
					if (AutoConnect)
					{
						AutoConnectNode(text9);
					}
					value2 = " and mirror node " + text9;
				}
				if (AutoConnect)
				{
					AutoConnectNode(text8);
				}
				SelectNode(text8);
				Changed?.Invoke($"Node {text8} placed at ({Mm(point.X)}; {Mm(point.Y)}) mm{value2}");
				break;
			}
			case EditMode.Member:
			{
				string text5 = text ?? "";
				bool flag = false;
				if (text == null)
				{
					BeforeChange?.Invoke();
					flag = true;
					text5 = Truss.NewNodeName();
					Truss.AddNode(text5, point.X, point.Y);
				}
				if (PendingNode != null && PendingNode != text5)
				{
					if (!flag)
					{
						BeforeChange?.Invoke();
					}
					if (Truss.AddMember(PendingNode, text5))
					{
						string value = "";
						if (Symmetry)
						{
							string text6 = EnsureMirrorNode(PendingNode);
							string text7 = EnsureMirrorNode(text5);
							if ((!(text6 == PendingNode) || !(text7 == text5)) && Truss.AddMember(text6, text7))
							{
								value = " + mirror " + text6 + "-" + text7;
							}
						}
						Changed?.Invoke($"Member {PendingNode}-{text5} added ({Mm(Truss.Length(PendingNode, text5))} mm){value}");
					}
				}
				else if (flag)
				{
					if (Symmetry)
					{
						EnsureMirrorNode(text5);
					}
					Changed?.Invoke("Node " + text5 + " placed");
				}
				PendingNode = text5;
				break;
			}
			case EditMode.Support:
				if (text != null)
				{
					SupportRequested?.Invoke(text);
				}
				break;
			case EditMode.Load:
				if (text != null)
				{
					LoadRequested?.Invoke(text);
				}
				break;
			case EditMode.Delete:
			{
				if (text != null)
				{
					BeforeChange?.Invoke();
					string text2 = (Symmetry ? MirrorOf(text) : null);
					Truss.RemoveNode(text);
					if (text2 != null && text2 != text)
					{
						Truss.RemoveNode(text2);
					}
					ClearSelection();
					Changed?.Invoke("Node " + text + " deleted" + ((text2 != null && text2 != text) ? (" (and mirror " + text2 + ")") : ""));
					break;
				}
				Member? member = MemberAt(position);
				if (!member.HasValue)
				{
					break;
				}
				Member valueOrDefault = member.GetValueOrDefault();
				BeforeChange?.Invoke();
				Member? member2 = null;
				if (Symmetry)
				{
					string text3 = MirrorOf(valueOrDefault.A);
					if (text3 != null)
					{
						string text4 = MirrorOf(valueOrDefault.B);
						if (text4 != null)
						{
							member2 = Truss.FindMember(text3, text4);
						}
					}
				}
				Truss.RemoveMember(valueOrDefault);
				if (member2.HasValue)
				{
					Member valueOrDefault2 = member2.GetValueOrDefault();
					if (valueOrDefault2 != valueOrDefault)
					{
						Truss.RemoveMember(valueOrDefault2);
					}
				}
				ClearSelection();
				Changed?.Invoke($"Member {valueOrDefault} deleted");
				break;
			}
			}
			InvalidateVisual();
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		Point position = e.GetPosition(this);
		Point point = (_cursor = ToWorld(position));
		Point? panStart = _panStart;
		if (panStart.HasValue)
		{
			Point valueOrDefault = panStart.GetValueOrDefault();
			_origin = new Point(_panOrigin.X + position.X - valueOrDefault.X, _panOrigin.Y + position.Y - valueOrDefault.Y);
			InvalidateVisual();
		}
		else if (_dragging && SelectedNode != null && e.LeftButton == MouseButtonState.Pressed)
		{
			if (!_dragChanged)
			{
				BeforeChange?.Invoke();
				_dragChanged = true;
			}
			Point point2 = Snap(point, SelectedNode);
			if (_dragOnAxis)
			{
				point2.X = Axis;
			}
			Truss.MoveNode(SelectedNode, new Vec3(point2.X, point2.Y, 0.0));
			if (_dragMirror != null && Truss.HasNode(_dragMirror))
			{
				Truss.MoveNode(_dragMirror, new Vec3(Mir(point2.X), point2.Y, 0.0));
			}
			Result = null;
			Design = null;
			InvalidateVisual();
			StatusText?.Invoke($"{SelectedNode}: x = {Mm(point2.X)} mm   y = {Mm(point2.Y)} mm");
		}
		else
		{
			EditMode mode = Mode;
			bool flag = (uint)(mode - 1) <= 1u;
			if (flag && !ReadOnly)
			{
				Point point3 = Target(point);
				string value = ((PendingNode != null && Truss.HasNode(PendingNode)) ? ("   L = " + Mm(Math.Sqrt(Math.Pow(point3.X - Truss.P(PendingNode).X, 2.0) + Math.Pow(point3.Y - Truss.P(PendingNode).Y, 2.0))) + " mm   (Shift = 15° steps)") : "");
				StatusText?.Invoke($"x = {Mm(point3.X)} mm   y = {Mm(point3.Y)} mm{value}");
				InvalidateVisual();
			}
			else
			{
				StatusText?.Invoke($"x = {Mm(point.X)} mm   y = {Mm(point.Y)} mm");
			}
		}
	}

	protected override void OnMouseUp(MouseButtonEventArgs e)
	{
		Point? panStart = _panStart;
		if (panStart.HasValue && (e.ChangedButton == MouseButton.Right || e.ChangedButton == MouseButton.Middle))
		{
			_panStart = null;
			ReleaseMouseCapture();
		}
		else if (_dragging && e.ChangedButton == MouseButton.Left)
		{
			_dragging = false;
			_guideX = (_guideY = null);
			ReleaseMouseCapture();
			if (_dragChanged && SelectedNode != null)
			{
				Vec3 vec = Truss.P(SelectedNode);
				Changed?.Invoke($"Node {SelectedNode} moved to ({Mm(vec.X)}; {Mm(vec.Y)}) mm" + ((_dragMirror != null) ? (" (mirror " + _dragMirror + " too)") : ""));
			}
			_dragMirror = null;
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.Key == Key.Escape)
		{
			ClearSelection();
			e.Handled = true;
		}
		base.OnKeyDown(e);
	}

	private FormattedText Tekst(string s, double grootte, Brush kleur, bool vet = false)
	{
		return new FormattedText(Lang.T(s), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, vet ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), grootte, kleur, _dpi);
	}

	private void TekstOp(DrawingContext dc, string s, Point p, double grootte, Brush kleur, bool midden = false, bool vlak = false, bool vet = false)
	{
		FormattedText formattedText = Tekst(s, grootte, kleur, vet);
		Point origin = (midden ? new Point(p.X - formattedText.Width / 2.0, p.Y - formattedText.Height / 2.0) : p);
		if (vlak)
		{
			dc.DrawRoundedRectangle(Kleuren.WitDoor, null, new Rect(origin.X - 3.0, origin.Y, formattedText.Width + 6.0, formattedText.Height), 3.0, 3.0);
		}
		dc.DrawText(formattedText, origin);
	}

	private static string Getal(double v)
	{
		return v.ToString("0.###", CultureInfo.CurrentCulture);
	}

	protected override void OnRender(DrawingContext dc)
	{
		TekenAchtergrond(dc);
		TekenRaster(dc);
		if (ToonEisen)
		{
			Requirements eisen = Truss.Eisen;
			if (eisen != null)
			{
				TekenEisen(dc, eisen);
			}
		}
		if (Symmetry)
		{
			TekenSymmetrie(dc);
		}
		TekenStaven(dc);
		TekenOpleggingen(dc);
		TekenLasten(dc);
		if (Result != null && ToonKrachten && !ShowDeformed)
		{
			TekenReacties(dc, Result);
		}
		TekenKnopen(dc);
		TekenTekenhulp(dc);
		TekenOverlay(dc);
	}

	private void Lucht(DrawingContext dc, string boven, string onder)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Kleuren.C(boven), Kleuren.C(onder), 90.0);
		linearGradientBrush.Freeze();
		dc.DrawRectangle(linearGradientBrush, null, Scherm);
	}

	private void TekenAchtergrond(DrawingContext dc)
	{
		double y = ToScreen(0.0, Vloer).Y;
		switch (Backdrop)
		{
		case Backdrop.Workshop:
		{
			Lucht(dc, "#f4f1ec", "#ebe6de");
			Pen pen4 = Kleuren.P(Kleuren.B("#d8d0c4", 0.6), 1.0);
			double num17 = 0.6;
			Point point3 = ToWorld(new Point(0.0, ActualHeight));
			Point point4 = ToWorld(new Point(ActualWidth, 0.0));
			for (double num18 = Math.Floor(point3.X / num17) * num17; num18 <= point4.X; num18 += num17)
			{
				dc.DrawLine(pen4, ToScreen(num18, Vloer), new Point(ToScreen(num18, 0.0).X, 0.0));
			}
			Rect rectangle = new Rect(ToScreen(-0.75, 1.15), ToScreen(-0.2, 0.55));
			if (rectangle.Right > 0.0)
			{
				dc.DrawRoundedRectangle(Kleuren.B("#c9a16b", 0.55), Kleuren.P(Kleuren.B("#9a7b3c", 0.6), 1.0), rectangle, 4.0, 4.0);
				for (double num19 = rectangle.Top + 8.0; num19 < rectangle.Bottom; num19 += 12.0)
				{
					for (double num20 = rectangle.Left + 8.0; num20 < rectangle.Right; num20 += 12.0)
					{
						dc.DrawEllipse(Kleuren.B("#7a5c2e", 0.35), null, new Point(num20, num19), 1.2, 1.2);
					}
				}
			}
			if (y < ActualHeight)
			{
				dc.DrawRectangle(Kleuren.B("#cfc8bd"), null, new Rect(0.0, y, ActualWidth, Math.Max(0.0, ActualHeight - y)));
				dc.DrawLine(Kleuren.P(Kleuren.B("#a89f92"), 2.0), new Point(0.0, y), new Point(ActualWidth, y));
				Pen pen5 = Kleuren.P(Kleuren.B("#b7aea1", 0.7), 1.0);
				for (double num21 = Math.Floor(point3.X / 0.4) * 0.4; num21 <= point4.X; num21 += 0.4)
				{
					dc.DrawLine(pen5, ToScreen(num21, Vloer), new Point(ToScreen(num21, 0.0).X, ActualHeight));
				}
			}
			break;
		}
		case Backdrop.Greenhouse:
		{
			Lucht(dc, "#cfe6fb", "#f3fbff");
			double num = 0.0;
			double num2 = 1.2;
			double num3 = 1.2;
			Requirements eisen = Truss.Eisen;
			if (eisen != null)
			{
				num = eisen.Bouwruimte.X0;
				num2 = eisen.Bouwruimte.X1;
				num3 = eisen.Bouwruimte.YMax;
			}
			else if (Truss.NodeCount > 0)
			{
				(num, num2, _, num3, _, _) = Truss.BBox();
			}
			double num4 = num - 0.18;
			double num5 = num2 + 0.18;
			double num6 = num3 + 0.08;
			double num7 = num3 + 0.08 + (num5 - num4) * 0.28;
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(ToScreen(num4, Vloer), isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(ToScreen(num4, num6), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(ToScreen((num4 + num5) / 2.0, num7), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(ToScreen(num5, num6), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(ToScreen(num5, Vloer), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(Kleuren.B("#e9f7f4", 0.65), Kleuren.P(Kleuren.B("#8aa0a8"), 2.2), streamGeometry);
			Pen pen = Kleuren.P(Kleuren.B("#8aa0a8", 0.7), 1.0);
			for (double num8 = num4 + 0.3; num8 < num5 - 0.05; num8 += 0.3)
			{
				double y2 = num6 + (num7 - num6) * (1.0 - Math.Abs(num8 - (num4 + num5) / 2.0) / ((num5 - num4) / 2.0));
				dc.DrawLine(pen, ToScreen(num8, Vloer), ToScreen(num8, y2));
			}
			dc.DrawLine(pen, ToScreen(num4, num6), ToScreen(num5, num6));
			if (!(y < ActualHeight))
			{
				break;
			}
			dc.DrawRectangle(Kleuren.B("#8d6e4f"), null, new Rect(0.0, y, ActualWidth, Math.Max(0.0, ActualHeight - y)));
			Random random = new Random(7);
			for (double num9 = num4 - 1.5; num9 < num5 + 1.5; num9 += 0.13)
			{
				if (Truss.Eisen == null || !(num9 > -0.02) || !(num9 < (Truss.Eisen?.Pallet.Breedte ?? 0.0) + 0.02))
				{
					double num10 = 0.06 + random.NextDouble() * 0.12;
					Point point = ToScreen(num9, Vloer);
					dc.DrawLine(Kleuren.P(Kleuren.B("#4e7d32"), 1.5), point, ToScreen(num9, Vloer + num10));
					dc.DrawEllipse(Kleuren.B("#6aa84f", 0.9), null, ToScreen(num9 - 0.02, Vloer + num10 * 0.7), 0.035 * _scale, 0.018 * _scale);
					dc.DrawEllipse(Kleuren.B("#7cbf5a", 0.9), null, ToScreen(num9 + 0.02, Vloer + num10 * 0.9), 0.03 * _scale, 0.016 * _scale);
				}
			}
			break;
		}
		case Backdrop.Quay:
		{
			Lucht(dc, "#bcdcf5", "#eef7ff");
			double x = 0.25;
			Requirements eisen2 = Truss.Eisen;
			if (eisen2 != null)
			{
				FreeSpace freeSpace = eisen2.VrijeRuimtes.FirstOrDefault((FreeSpace r) => r.Y1 <= 1E-09);
				if (freeSpace != null)
				{
					x = freeSpace.X0;
				}
			}
			double vloer = Vloer;
			double x2 = ToScreen(x, vloer).X;
			double y3 = ToScreen(0.0, vloer - 0.12).Y;
			dc.DrawRectangle(Kleuren.B("#3f88c5", 0.85), null, new Rect(x2, y3, Math.Max(0.0, ActualWidth - x2), Math.Max(0.0, ActualHeight - y3)));
			Pen pen2 = Kleuren.P(Kleuren.B("#ffffff", 0.5), 1.2);
			for (double num14 = y3 + 6.0; num14 < ActualHeight; num14 += 14.0)
			{
				for (double num15 = x2 + num14 / 14.0 % 2.0 * 12.0; num15 < ActualWidth; num15 += 28.0)
				{
					dc.DrawLine(pen2, new Point(num15, num14), new Point(num15 + 10.0, num14));
				}
			}
			dc.DrawRectangle(Kleuren.B("#9e9e9e"), Kleuren.P(Kleuren.B("#6d6d6d"), 1.5), new Rect(-5.0, ToScreen(0.0, vloer).Y, x2 + 5.0, Math.Max(0.0, ActualHeight)));
			Pen pen3 = Kleuren.P(Kleuren.B("#7d7d7d", 0.6), 1.0);
			for (double num16 = ToScreen(0.0, vloer).Y + 16.0; num16 < ActualHeight; num16 += 16.0)
			{
				dc.DrawLine(pen3, new Point(0.0, num16), new Point(x2, num16));
			}
			dc.DrawRectangle(Kleuren.B("#f2c94c"), null, new Rect(x2 - 6.0, ToScreen(0.0, vloer).Y, 6.0, 10.0));
			break;
		}
		case Backdrop.Sky:
		{
			Lucht(dc, "#7fb5e8", "#e8f3ff");
			Point center = new Point(ActualWidth * 0.85, ActualHeight * 0.15);
			dc.DrawEllipse(Kleuren.B("#fff3b0", 0.6), null, center, 46.0, 46.0);
			dc.DrawEllipse(Kleuren.B("#ffe066"), null, center, 26.0, 26.0);
			(double, double)[] array = new (double, double)[3]
			{
				(0.2, 0.18),
				(0.55, 0.1),
				(0.4, 0.3)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(double, double) tuple2 = array[i];
				double item = tuple2.Item1;
				double item2 = tuple2.Item2;
				Point point2 = new Point(ActualWidth * item, ActualHeight * item2);
				(double, double, double)[] array2 = new (double, double, double)[4]
				{
					(0.0, 0.0, 22.0),
					(24.0, 4.0, 18.0),
					(-22.0, 6.0, 16.0),
					(8.0, -10.0, 18.0)
				};
				for (int j = 0; j < array2.Length; j++)
				{
					var (num11, num12, num13) = array2[j];
					dc.DrawEllipse(Kleuren.B("#ffffff", 0.8), null, new Point(point2.X + num11, point2.Y + num12), num13 * 1.4, num13);
				}
			}
			if (y < ActualHeight)
			{
				dc.DrawRectangle(Kleuren.B("#a5c882"), null, new Rect(0.0, y, ActualWidth, Math.Max(0.0, ActualHeight - y)));
			}
			break;
		}
		case Backdrop.Blueprint:
			dc.DrawRectangle(Kleuren.B("#0d3b66"), null, Scherm);
			break;
		case Backdrop.Image:
			dc.DrawRectangle(Kleuren.Achtergrond, null, Scherm);
			if (BackdropImage != null)
			{
				Rect backdropRect = BackdropRect;
				dc.PushOpacity(0.75);
				dc.DrawImage(BackdropImage, new Rect(ToScreen(backdropRect.X, backdropRect.Y + backdropRect.Height), ToScreen(backdropRect.X + backdropRect.Width, backdropRect.Y)));
				dc.Pop();
			}
			break;
		default:
			dc.DrawRectangle(Kleuren.Achtergrond, null, Scherm);
			break;
		}
	}

	private void TekenRaster(DrawingContext dc)
	{
		Backdrop backdrop = Backdrop;
		bool flag = (((uint)(backdrop - 1) <= 3u || backdrop == Backdrop.Image) ? true : false);
		bool flag2 = flag;
		Pen pen;
		if (Dark)
		{
			pen = Kleuren.P(Kleuren.B("#ffffff", 0.07), 1.0);
		}
		else
		{
			pen = (flag2 ? Kleuren.P(Kleuren.B("#1f3b5c", 0.035), 1.0) : Kleuren.RasterPen);
		}
		Pen pen2;
		if (Dark)
		{
			pen2 = Kleuren.P(Kleuren.B("#ffffff", 0.18), 1.0);
		}
		else
		{
			pen2 = (flag2 ? Kleuren.P(Kleuren.B("#1f3b5c", 0.08), 1.0) : Kleuren.RasterHoofdPen);
		}
		Brush kleur = (Dark ? Kleuren.B("#cfe3ff", 0.8) : Kleuren.TekstZacht);
		double num = GridStep();
		double num2 = num / 5.0;
		Point point = ToWorld(new Point(0.0, ActualHeight));
		Point point2 = ToWorld(new Point(ActualWidth, 0.0));
		if (num2 * _scale >= 8.0)
		{
			for (double num3 = Math.Floor(point.X / num2) * num2; num3 <= point2.X; num3 += num2)
			{
				dc.DrawLine(pen, new Point(ToScreen(num3, 0.0).X, 0.0), new Point(ToScreen(num3, 0.0).X, ActualHeight));
			}
			for (double num4 = Math.Floor(point.Y / num2) * num2; num4 <= point2.Y; num4 += num2)
			{
				dc.DrawLine(pen, new Point(0.0, ToScreen(0.0, num4).Y), new Point(ActualWidth, ToScreen(0.0, num4).Y));
			}
		}
		bool flag3 = num < 5.0;
		for (double num5 = Math.Floor(point.X / num) * num; num5 <= point2.X; num5 += num)
		{
			double x = ToScreen(num5, 0.0).X;
			dc.DrawLine(pen2, new Point(x, 0.0), new Point(x, ActualHeight));
			TekstOp(dc, flag3 ? Getal(Math.Round(num5 * 1000.0, 6)) : Getal(Math.Round(num5, 9)), new Point(x + 2.0, ActualHeight - 16.0), 10.0, kleur);
		}
		for (double num6 = Math.Floor(point.Y / num) * num; num6 <= point2.Y; num6 += num)
		{
			double y = ToScreen(0.0, num6).Y;
			dc.DrawLine(pen2, new Point(0.0, y), new Point(ActualWidth, y));
			TekstOp(dc, flag3 ? Getal(Math.Round(num6 * 1000.0, 6)) : Getal(Math.Round(num6, 9)), new Point(3.0, y - 14.0), 10.0, kleur);
		}
		TekstOp(dc, flag3 ? "mm" : "m", new Point(ActualWidth - 26.0, ActualHeight - 16.0), 10.0, kleur, midden: false, vlak: false, vet: true);
		Point point3 = ToScreen(0.0, 0.0);
		Pen pen3 = (Dark ? Kleuren.P(Kleuren.B("#ffffff", 0.4), 1.0) : Kleuren.AsPen);
		dc.DrawLine(pen3, new Point(point3.X, 0.0), new Point(point3.X, ActualHeight));
		dc.DrawLine(pen3, new Point(0.0, point3.Y), new Point(ActualWidth, point3.Y));
	}

	private Rect WereldRect(double x0, double y0, double x1, double y1)
	{
		return new Rect(ToScreen(x0, y0), ToScreen(x1, y1));
	}

	private void TekenEisen(DrawingContext dc, Requirements e)
	{
		dc.DrawRectangle(Kleuren.Pallet, Kleuren.PalletPen, WereldRect(0.0, -0.06, e.Pallet.Breedte, -0.012));
		for (double num = 0.05; num < e.Pallet.Breedte; num += 0.1)
		{
			dc.DrawLine(Kleuren.P(Kleuren.B("#9a7b3c", 0.35), 1.0), ToScreen(num, -0.06), ToScreen(num, -0.012));
		}
		foreach (BasePlate item in e.Grondplaten)
		{
			dc.DrawRectangle(Kleuren.Plaat, Kleuren.OplegPen, WereldRect(item.X0, -0.012, item.X1, 0.0));
			double[] array = new double[2]
			{
				item.X0 + 0.02,
				item.X1 - 0.02
			};
			foreach (double x in array)
			{
				if (item.X1 - item.X0 > 0.05)
				{
					dc.DrawEllipse(Kleuren.B("#4d5a66"), null, ToScreen(x, -0.006), Math.Max(2.0, 0.005 * _scale), Math.Max(2.0, 0.005 * _scale));
				}
			}
		}
		foreach (FreeSpace vrijeRuimte in e.VrijeRuimtes)
		{
			bool flag = vrijeRuimte.Y1 <= 1E-09;
			Rect rect = WereldRect(vrijeRuimte.X0, vrijeRuimte.Y0, vrijeRuimte.X1, vrijeRuimte.Y1);
			dc.DrawRectangle(flag ? Kleuren.Water : Kleuren.Vrij, Kleuren.VrijPen, rect);
			if (!flag)
			{
				Pen pen = Kleuren.P(Kleuren.B("#2e86de", 0.18), 1.0);
				dc.PushClip(new RectangleGeometry(rect));
				for (double num2 = 0.0 - rect.Height; num2 < rect.Width; num2 += 14.0)
				{
					dc.DrawLine(pen, new Point(rect.X + num2, rect.Bottom), new Point(rect.X + num2 + rect.Height, rect.Top));
				}
				dc.Pop();
				TekstOp(dc, $"keep clear {(vrijeRuimte.X1 - vrijeRuimte.X0) * 1000.0:0} × {(vrijeRuimte.Y1 - vrijeRuimte.Y0) * 1000.0:0}", new Point(rect.X + rect.Width / 2.0, rect.Y + rect.Height / 2.0), 11.0, Kleuren.VrijTekst, midden: true, vlak: true);
			}
		}
		foreach (CircleSpace cirkel in e.Cirkels)
		{
			dc.DrawEllipse(Kleuren.Cirkel, Kleuren.CirkelPen, ToScreen(cirkel.X, cirkel.Y), cirkel.D / 2.0 * _scale, cirkel.D / 2.0 * _scale);
		}
		BuildSpace bouwruimte = e.Bouwruimte;
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(ToScreen(bouwruimte.X0, 0.0), isFilled: false, isClosed: false);
			streamGeometryContext.LineTo(ToScreen(bouwruimte.X0, bouwruimte.YMax), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(ToScreen(bouwruimte.X1, bouwruimte.YMax), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(ToScreen(bouwruimte.X1, 0.0), isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		dc.DrawGeometry(null, Kleuren.EisPen, streamGeometry);
		TekstOp(dc, $"max. height {bouwruimte.YMax * 1000.0:0} mm", ToScreen(bouwruimte.X0 + 0.01, bouwruimte.YMax) + new Vector(2.0, -16.0), 10.5, Kleuren.Eis, midden: false, vlak: true);
		LoadPoint lastpunt = e.Lastpunt;
		double num3;
		if (lastpunt.Soort == "haak")
		{
			num3 = lastpunt.YMin;
		}
		else
		{
			num3 = ((e.Cirkels.Count > 0) ? e.Cirkels[0].Y : lastpunt.YMin);
		}
		Pijl(dc, ToScreen(lastpunt.X, num3), ToScreen(lastpunt.X, num3 - 0.14), Kleuren.Eis, 1.6);
		TekstOp(dc, $"{e.Massa:0.#} kg", ToScreen(lastpunt.X, num3 - 0.08) + new Vector(5.0, 0.0), 11.0, Kleuren.Eis, midden: false, vlak: true);
	}

	private void TekenSymmetrie(DrawingContext dc)
	{
		double x = ToScreen(Axis, 0.0).X;
		dc.DrawLine(Kleuren.SymmetriePen, new Point(x, 0.0), new Point(x, ActualHeight));
		TekstOp(dc, $"symmetry  x = {Axis * 1000.0:0} mm", new Point(x + 6.0, 34.0), 10.5, Kleuren.Symmetrie, midden: false, vlak: true, vet: true);
	}

	private MemberEval? Eval(Member m)
	{
		return Design?.Members.FirstOrDefault((MemberEval x) => x.Member == m);
	}

	private Profiel? ProfileOf(Member m)
	{
		if (!Truss.Profiles.TryGetValue(m, out string value))
		{
			return null;
		}
		return Profielen.Zoek(value);
	}

	private Color MemberColor(Member m, double fmax)
	{
		Color result = (Dark ? Kleuren.C("#e8f1ff") : Kleuren.C("#34495e"));
		double? num = ((Result != null && Result.Forces.TryGetValue(m, out var value)) ? new double?(value) : ((double?)null));
		switch (ColorBy)
		{
		case ColorMode.Force:
			if (num.HasValue)
			{
				double valueOrDefault2 = num.GetValueOrDefault();
				return Kleuren.Sample(Kleuren.ForceScale, valueOrDefault2 / fmax);
			}
			return result;
		case ColorMode.Utilisation:
		{
			MemberEval memberEval = Eval(m);
			if ((object)memberEval != null && memberEval.HasProfile)
			{
				return Kleuren.Sample(Kleuren.UtilScale, memberEval.Util);
			}
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				return Kleuren.Sample(Kleuren.UtilScale, Math.Abs(valueOrDefault) / fmax);
			}
			return result;
		}
		case ColorMode.Material:
		{
			Profiel profiel = ProfileOf(m);
			if (profiel != null)
			{
				return Kleuren.MetalColor(DesignCheck.MaterialOf(profiel, DefaultMaterial ?? Materialen.Alle[0]));
			}
			return Kleuren.C("#8a96a3");
		}
		default:
			return result;
		}
	}

	private void TekenStaven(DrawingContext dc)
	{
		TrussResult result = Result;
		double num = Math.Max(result?.MaxAbsForce ?? 1.0, 1E-09);
		bool flag = ToonLabels && Truss.Members.Count <= 160;
		if (ShowDeformed && DeformFactor > 0.0)
		{
			foreach (Member member in Truss.Members)
			{
				dc.DrawLine(Kleuren.OrigineelPen, ToScreen(Truss.P(member.A)), ToScreen(Truss.P(member.B)));
			}
		}
		double value = default;
		foreach (Member member2 in Truss.Members)
		{
			Point point = ToScreen(Pos(member2.A));
			Point point2 = ToScreen(Pos(member2.B));
			Color c = MemberColor(member2, num);
			Profiel profiel = (ShowProfiles ? ProfileOf(member2) : null);
			double num2 = 2.2;
			bool flag2;
			if (profiel != null)
			{
				num2 = Math.Clamp(profiel.H / 1000.0 * _scale, 3.0, 22.0);
			}
			else
			{
				flag2 = result?.Forces.TryGetValue(member2, out value) ?? false;
				if (flag2)
				{
					ColorMode colorBy = ColorBy;
					bool flag3 = (uint)(colorBy - 1) <= 1u;
					flag2 = flag3;
				}
				if (flag2)
				{
					num2 = 1.6 + 4.0 * Math.Abs(value) / num;
				}
			}
			Member? selectedMember = SelectedMember;
			if (selectedMember.HasValue)
			{
				Member valueOrDefault = selectedMember.GetValueOrDefault();
				if (valueOrDefault == member2)
				{
					dc.DrawLine(Kleuren.P(Kleuren.Selectie, num2 + 7.0), point, point2);
				}
			}
			Color c2 = Kleuren.Darker(c, 0.55);
			dc.DrawLine(new Pen(Kleuren.B(c2), num2 + 1.6)
			{
				StartLineCap = PenLineCap.Flat,
				EndLineCap = PenLineCap.Flat
			}, point, point2);
			dc.DrawLine(new Pen(Kleuren.B(c), num2)
			{
				StartLineCap = PenLineCap.Flat,
				EndLineCap = PenLineCap.Flat
			}, point, point2);
			flag2 = profiel != null;
			if (flag2)
			{
				bool flag3;
				switch (profiel.Vorm)
				{
				case "U":
				case "hoek":
				case "2U":
				case "2L":
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = flag3;
			}
			if (flag2 && num2 >= 6.0)
			{
				Vector vector = point2 - point;
				if (vector.Length > 1.0)
				{
					vector.Normalize();
					Vector vector2 = new Vector(0.0 - vector.Y, vector.X) * (num2 / 2.0 - 1.5);
					dc.DrawLine(Kleuren.P(Kleuren.B(c2, 0.8), 1.0), point + vector2, point2 + vector2);
					string vorm = profiel.Vorm;
					if ((vorm == "U" || vorm == "2U") ? true : false)
					{
						dc.DrawLine(Kleuren.P(Kleuren.B(c2, 0.8), 1.0), point - vector2, point2 - vector2);
					}
				}
			}
			Point point3 = new Point((point.X + point2.X) / 2.0, (point.Y + point2.Y) / 2.0);
			double length = (point2 - point).Length;
			if (profiel != null && length > 50.0)
			{
				TekenDoorsnede(dc, profiel, point3, Kleuren.Darker(Kleuren.MetalColor(DesignCheck.MaterialOf(profiel, DefaultMaterial ?? Materialen.Alle[0])), 0.85));
			}
			if (!flag || !(length > 36.0))
			{
				continue;
			}
			List<string> list = new List<string>();
			if (ShowMemberNames && Labels != null && Labels.TryGetValue(member2, out string value2))
			{
				list.Add(value2);
			}
			bool flag4 = length < 110.0;
			if ((!flag4 || list.Count <= 0 || ColorBy == ColorMode.Utilisation) && ToonKrachten && result != null && result.Forces.TryGetValue(member2, out var value3))
			{
				if (ColorBy == ColorMode.Utilisation)
				{
					MemberEval memberEval = Eval(member2);
					if ((object)memberEval != null && memberEval.HasProfile)
					{
						list.Add($"{memberEval.Util * 100.0:0}%");
						goto IL_05c3;
					}
				}
				list.Add(value3.ToString("+0.000;-0.000;0", CultureInfo.CurrentCulture) + " kN");
			}
			goto IL_05c3;
			IL_05c3:
			if (profiel != null && ShowProfiles && !flag4)
			{
				list.Add(Tr.ProfileShort(profiel));
			}
			if (list.Count > 0)
			{
				Point p = ((profiel != null && length > 50.0) ? (point3 + new Vector(0.0, 22.0)) : point3);
				TekstOp(dc, string.Join("  ", list), p, 10.5, Kleuren.B(Kleuren.Darker(c, 0.7)), midden: true, vlak: true);
			}
		}
	}

	private void TekenDoorsnede(DrawingContext dc, Profiel p, Point c, Color kleur)
	{
		double s = 9.0;
		dc.DrawRoundedRectangle(Kleuren.B("#ffffff", 0.95), Kleuren.P(Kleuren.B("#9aa5b1"), 0.8), new Rect(c.X - s - 3.0, c.Y - s - 3.0, 2.0 * s + 6.0, 2.0 * s + 6.0), 4.0, 4.0);
		Pen pen = new Pen(Kleuren.B(kleur), 2.4)
		{
			StartLineCap = PenLineCap.Square,
			EndLineCap = PenLineCap.Square,
			LineJoin = PenLineJoin.Miter
		};
		StreamGeometry streamGeometry = new StreamGeometry();
		StreamGeometryContext x = streamGeometry.Open();
		try
		{
			switch (p.Vorm)
			{
			case "strip":
				Poly(new (double, double)[2]
				{
					(-0.8, 0.0),
					(0.8, 0.0)
				});
				break;
			case "hoek":
				Poly(new (double, double)[3]
				{
					(-0.6, -0.7),
					(-0.6, 0.6),
					(0.7, 0.6)
				});
				break;
			case "U":
				Poly(new (double, double)[4]
				{
					(0.6, -0.7),
					(-0.5, -0.7),
					(-0.5, 0.7),
					(0.6, 0.7)
				});
				break;
			case "2L":
				Poly(new (double, double)[3]
				{
					(-0.12, -0.75),
					(-0.12, 0.6),
					(-0.85, 0.6)
				});
				Poly(new (double, double)[3]
				{
					(0.12, -0.75),
					(0.12, 0.6),
					(0.85, 0.6)
				});
				break;
			case "2U":
				Poly(new (double, double)[4]
				{
					(-0.8, -0.7),
					(-0.12, -0.7),
					(-0.12, 0.7),
					(-0.8, 0.7)
				});
				Poly(new (double, double)[4]
				{
					(0.8, -0.7),
					(0.12, -0.7),
					(0.12, 0.7),
					(0.8, 0.7)
				});
				break;
			case "buis":
				x.BeginFigure(new Point(c.X + 0.7 * s, c.Y), isFilled: false, isClosed: true);
				x.ArcTo(new Point(c.X - 0.7 * s, c.Y), new Size(0.7 * s, 0.7 * s), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
				x.ArcTo(new Point(c.X + 0.7 * s, c.Y), new Size(0.7 * s, 0.7 * s), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
				break;
			default:
				Poly(new (double, double)[5]
				{
					(-0.65, -0.65),
					(0.65, -0.65),
					(0.65, 0.65),
					(-0.65, 0.65),
					(-0.65, -0.65)
				});
				break;
			}
		}
		finally
		{
			if (x != null)
			{
				((IDisposable)x).Dispose();
			}
		}
		streamGeometry.Freeze();
		dc.DrawGeometry(null, pen, streamGeometry);
		void Poly((double, double)[] pts)
		{
			x.BeginFigure(new Point(c.X + pts[0].Item1 * s, c.Y + pts[0].Item2 * s), isFilled: false, isClosed: false);
			foreach (var item in pts.Skip(1))
			{
				x.LineTo(new Point(c.X + item.Item1 * s, c.Y + item.Item2 * s), isStroked: true, isSmoothJoin: true);
			}
		}
	}

	private void TekenKnopen(DrawingContext dc)
	{
		bool flag = ToonLabels && Truss.NodeCount <= 160;
		Brush kleur = (Dark ? Kleuren.B("#ffffff") : Kleuren.Tekst);
		foreach (string nodeName in Truss.NodeNames)
		{
			Point point = ToScreen(Pos(nodeName));
			if (nodeName == SelectedNode || nodeName == PendingNode)
			{
				dc.DrawEllipse(null, Kleuren.SelectiePen, point, 8.0, 8.0);
			}
			dc.DrawEllipse(Kleuren.Wit, Kleuren.KnoopPen, point, 4.0, 4.0);
			if (flag)
			{
				TekstOp(dc, nodeName, point + new Vector(6.0, -18.0), 11.0, kleur, midden: false, vlak: false, vet: true);
			}
		}
	}

	private void TekenOpleggingen(DrawingContext dc)
	{
		foreach (KeyValuePair<string, string> item in Truss.SupportsByNode)
		{
			if (!Truss.HasNode(item.Key))
			{
				continue;
			}
			Point startPoint = ToScreen(Pos(item.Key));
			double num = 13.0;
			bool flag = item.Value == "rol-verticaal";
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(startPoint, isFilled: true, isClosed: true);
				if (flag)
				{
					streamGeometryContext.LineTo(new Point(startPoint.X - num, startPoint.Y - num * 0.7), isStroked: true, isSmoothJoin: false);
					streamGeometryContext.LineTo(new Point(startPoint.X - num, startPoint.Y + num * 0.7), isStroked: true, isSmoothJoin: false);
				}
				else
				{
					streamGeometryContext.LineTo(new Point(startPoint.X - num * 0.7, startPoint.Y + num), isStroked: true, isSmoothJoin: false);
					streamGeometryContext.LineTo(new Point(startPoint.X + num * 0.7, startPoint.Y + num), isStroked: true, isSmoothJoin: false);
				}
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(Kleuren.Plaat, Kleuren.OplegPen, streamGeometry);
			if (item.Value.StartsWith("rol"))
			{
				if (flag)
				{
					dc.DrawLine(Kleuren.OplegPen, new Point(startPoint.X - num - 4.0, startPoint.Y - num), new Point(startPoint.X - num - 4.0, startPoint.Y + num));
				}
				else
				{
					dc.DrawLine(Kleuren.OplegPen, new Point(startPoint.X - num, startPoint.Y + num + 4.0), new Point(startPoint.X + num, startPoint.Y + num + 4.0));
				}
			}
			else if (!flag)
			{
				for (int i = -2; i <= 2; i++)
				{
					dc.DrawLine(Kleuren.OplegPen, new Point(startPoint.X + (double)(i * 5), startPoint.Y + num), new Point(startPoint.X + (double)(i * 5) - 4.0, startPoint.Y + num + 5.0));
				}
			}
		}
	}

	private static void Pijl(DrawingContext dc, Point van, Point naar, Brush kleur, double dikte)
	{
		Pen pen = Kleuren.P(kleur, dikte);
		dc.DrawLine(pen, van, naar);
		Vector vector = naar - van;
		if (!(vector.Length < 1E-06))
		{
			vector.Normalize();
			Vector vector2 = new Vector(0.0 - vector.Y, vector.X);
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(naar, isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(naar - vector * 10.0 + vector2 * 4.0, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(naar - vector * 10.0 - vector2 * 4.0, isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(kleur, null, streamGeometry);
		}
	}

	private void TekenLasten(DrawingContext dc)
	{
		if (Truss.Loads.Count == 0)
		{
			return;
		}
		double num = Truss.Loads.Values.Max((Vec3 f) => Math.Sqrt(f.X * f.X + f.Y * f.Y));
		if (num < 1E-12)
		{
			return;
		}
		foreach (KeyValuePair<string, Vec3> load in Truss.Loads)
		{
			if (Truss.HasNode(load.Key))
			{
				Vec3 value = load.Value;
				double num2 = Math.Sqrt(value.X * value.X + value.Y * value.Y);
				if (!(num2 < 1E-12))
				{
					Point point = ToScreen(Pos(load.Key));
					Vector vector = new Vector(value.X, 0.0 - value.Y) * (55.0 / num);
					Pijl(dc, point - vector, point, Kleuren.Last, 2.2);
					TekstOp(dc, $"{num2:0.###} kN ({num2 * 1000.0 / 9.81:0.#} kg)", point - vector * 1.3, 11.0, Kleuren.Last, midden: true, vlak: true, vet: true);
				}
			}
		}
	}

	private void TekenReacties(DrawingContext dc, TrussResult r)
	{
		double num = ((r.Reactions.Count == 0) ? 1.0 : Math.Max(r.Reactions.Max((Reaction x) => Math.Abs(x.Value)), 1E-12));
		foreach (Reaction reaction in r.Reactions)
		{
			if (!(Math.Abs(reaction.Value) < 1E-06) && Truss.HasNode(reaction.Node))
			{
				Point point = ToScreen(Truss.P(reaction.Node));
				Vector vector = new Vector(reaction.Direction.X, 0.0 - reaction.Direction.Y) * (reaction.Value / num * 45.0);
				Pijl(dc, point - vector, point, Kleuren.Reactie, 2.0);
				TekstOp(dc, reaction.Value.ToString("+0.000;-0.000", CultureInfo.CurrentCulture), point - vector * 1.3, 10.5, Kleuren.Reactie, midden: true, vlak: true, vet: true);
			}
		}
	}

	private void TekenTekenhulp(DrawingContext dc)
	{
		if (ReadOnly)
		{
			return;
		}
		EditMode mode = Mode;
		bool flag = (uint)(mode - 1) <= 1u;
		if (!flag && !_dragging)
		{
			return;
		}
		Point point = ((_dragging && SelectedNode != null) ? new Point(Truss.P(SelectedNode).X, Truss.P(SelectedNode).Y) : Target(_cursor));
		Point point2 = ToScreen(point.X, point.Y);
		double? guideX = _guideX;
		if (guideX.HasValue)
		{
			double valueOrDefault = guideX.GetValueOrDefault();
			dc.DrawLine(Kleuren.GidsPen, new Point(ToScreen(valueOrDefault, 0.0).X, 0.0), new Point(ToScreen(valueOrDefault, 0.0).X, ActualHeight));
		}
		guideX = _guideY;
		if (guideX.HasValue)
		{
			double valueOrDefault2 = guideX.GetValueOrDefault();
			dc.DrawLine(Kleuren.GidsPen, new Point(0.0, ToScreen(0.0, valueOrDefault2).Y), new Point(ActualWidth, ToScreen(0.0, valueOrDefault2).Y));
		}
		if (_dragging)
		{
			return;
		}
		if (PendingNode != null && Truss.HasNode(PendingNode))
		{
			Vec3 p = Truss.P(PendingNode);
			Point point3 = ToScreen(p);
			dc.DrawLine(Kleuren.RubberPen, point3, point2);
			double num = Math.Sqrt((point.X - p.X) * (point.X - p.X) + (point.Y - p.Y) * (point.Y - p.Y));
			if (num > 1E-09)
			{
				double value = Math.Atan2(point.Y - p.Y, point.X - p.X) * 180.0 / Math.PI;
				TekstOp(dc, $"L = {num * 1000.0:0} mm   {value:0.0}°", new Point((point3.X + point2.X) / 2.0, (point3.Y + point2.Y) / 2.0 + 14.0), 11.0, Kleuren.Last, midden: true, vlak: true);
			}
			if (Symmetry && (!OnAxis(p.X) || !OnAxis(point.X)))
			{
				dc.DrawLine(Kleuren.P(Kleuren.B("#7b1fa2", 0.55), 1.2, 4.0, 3.0), ToScreen(Mir(p.X), p.Y), ToScreen(Mir(point.X), point.Y));
			}
		}
		dc.DrawEllipse(null, Kleuren.RubberPen, point2, 5.0, 5.0);
		if (Symmetry && !OnAxis(point.X))
		{
			dc.DrawEllipse(null, Kleuren.P(Kleuren.B("#7b1fa2", 0.7), 1.2, 3.0, 2.0), ToScreen(Mir(point.X), point.Y), 5.0, 5.0);
		}
	}

	private void TekenOverlay(DrawingContext dc)
	{
		if (Truss.NodeCount == 0 && !ReadOnly)
		{
			FormattedText formattedText = Tekst("Start here", 20.0, Kleuren.Tekst, vet: true);
			FormattedText formattedText2 = Tekst("Pick a template on the Home screen (KUBO, Octatube, Mammoet, or a truss generator),\nor click  Node  and click in the grid, then  Member  to connect nodes.\nTip: place a few nodes and press  Auto members  to connect them for you.", 13.0, Kleuren.TekstZacht);
			double num = Math.Max(formattedText.Width, formattedText2.Width) + 44.0;
			double num2 = formattedText.Height + formattedText2.Height + 38.0;
			Rect rectangle = new Rect(ActualWidth / 2.0 - num / 2.0, ActualHeight / 2.0 - num2 / 2.0, num, num2);
			dc.DrawRoundedRectangle(Kleuren.Wit, Kleuren.P(Kleuren.B("#d9dee5"), 1.0), rectangle, 10.0, 10.0);
			dc.DrawText(formattedText, new Point(rectangle.X + 22.0, rectangle.Y + 15.0));
			dc.DrawText(formattedText2, new Point(rectangle.X + 22.0, rectangle.Y + 22.0 + formattedText.Height));
		}
		if (!string.IsNullOrEmpty(Hint) && !ReadOnly)
		{
			FormattedText formattedText3 = Tekst(Hint, 12.5, Kleuren.B("#123a6b"));
			Rect rectangle2 = new Rect(12.0, 10.0, formattedText3.Width + 22.0, formattedText3.Height + 10.0);
			dc.DrawRoundedRectangle(Kleuren.B("#eaf2ff", 0.95), Kleuren.P(Kleuren.B("#9cc3ea"), 1.0), rectangle2, 7.0, 7.0);
			dc.DrawText(formattedText3, new Point(rectangle2.X + 11.0, rectangle2.Y + 5.0));
		}
		TekenLegenda(dc);
	}

	private void TekenLegenda(DrawingContext dc)
	{
		if (Truss.Members.Count == 0)
		{
			return;
		}
		new List<(Action<Rect>, double)>();
		double num = 270.0;
		string s = null;
		Kleuren.Stop[] array = null;
		string[] array2 = Array.Empty<string>();
		double[] array3 = Array.Empty<double>();
		if (ColorBy == ColorMode.Utilisation && Result != null)
		{
			array = Kleuren.UtilScale;
			s = (UtilFromDesign ? $"Utilisation (forces × safety factor {Design.Settings.SafetyFactor:0.##})" : "Relative load  |N| / |N|max  (no profiles yet)");
			array2 = new string[6] { "0", "50", "70", "85", "100", ">125 %" };
			array3 = new double[6] { 0.0, 0.5, 0.7, 0.85, 1.0, 1.25 };
		}
		else if (ColorBy == ColorMode.Force && Result != null)
		{
			array = Kleuren.ForceScale;
			double maxAbsForce = Result.MaxAbsForce;
			s = "Axial force  (blue = compression, red = tension)";
			array2 = new string[5]
			{
				$"-{maxAbsForce:0.00}",
				$"-{maxAbsForce / 2.0:0.00}",
				"0",
				$"+{maxAbsForce / 2.0:0.00}",
				$"+{maxAbsForce:0.00} kN"
			};
			array3 = new double[5] { -1.0, -0.5, 0.0, 0.5, 1.0 };
		}
		double num2 = 12.0;
		if (array != null)
		{
			double num3 = 64.0;
			double num4 = ActualHeight - num3 - 12.0 - (double)(ShowDeformed ? 22 : 0);
			Rect rectangle = new Rect(num2 - 2.0, num4, num + 24.0, num3 + (double)(ShowDeformed ? 22 : 0));
			dc.DrawRoundedRectangle(Kleuren.B("#ffffff", 0.93), Kleuren.P(Kleuren.B("#d9dee5"), 1.0), rectangle, 8.0, 8.0);
			dc.DrawText(Tekst(s, 11.5, Kleuren.Tekst, vet: true), new Point(num2 + 10.0, num4 + 6.0));
			Rect rectangle2 = new Rect(num2 + 10.0, num4 + 26.0, num, 12.0);
			dc.DrawRoundedRectangle(Kleuren.Gradient(array), Kleuren.P(Kleuren.B("#9aa5b1"), 0.8), rectangle2, 3.0, 3.0);
			double at = array[0].At;
			double at2 = array[^1].At;
			for (int i = 0; i < array2.Length; i++)
			{
				double num5 = rectangle2.X + (array3[i] - at) / (at2 - at) * rectangle2.Width;
				dc.DrawLine(Kleuren.P(Kleuren.B("#5f6b7a"), 1.0), new Point(num5, rectangle2.Bottom), new Point(num5, rectangle2.Bottom + 4.0));
				FormattedText formattedText = Tekst(array2[i], 10.0, Kleuren.TekstZacht);
				dc.DrawText(formattedText, new Point(Math.Clamp(num5 - formattedText.Width / 2.0, rectangle2.X - 4.0, rectangle2.Right - formattedText.Width + 18.0), rectangle2.Bottom + 5.0));
			}
			if (ShowDeformed)
			{
				TekenDoorbuigRegel(dc, new Point(num2 + 10.0, num4 + num3));
			}
		}
		else if (ColorBy == ColorMode.Material)
		{
			double num6 = ActualHeight - 46.0;
			dc.DrawRoundedRectangle(rectangle: new Rect(num2 - 2.0, num6 - 4.0, 330.0, 36.0), brush: Kleuren.B("#ffffff", 0.93), pen: Kleuren.P(Kleuren.B("#d9dee5"), 1.0), radiusX: 8.0, radiusY: 8.0);
			double num7 = num2 + 10.0;
			(Color, string)[] array4 = new (Color, string)[3]
			{
				(Kleuren.C("#2f6db5"), "Steel"),
				(Kleuren.C("#aab6c3"), "Aluminium"),
				(Kleuren.C("#8a96a3"), "No profile")
			};
			for (int j = 0; j < array4.Length; j++)
			{
				var (c, s2) = array4[j];
				dc.DrawRoundedRectangle(Kleuren.B(c), Kleuren.P(Kleuren.B(Kleuren.Darker(c, 0.55)), 1.0), new Rect(num7, num6 + 7.0, 26.0, 12.0), 2.0, 2.0);
				dc.DrawText(Tekst(s2, 11.5, Kleuren.Tekst), new Point(num7 + 32.0, num6 + 4.0));
				num7 += 105.0;
			}
		}
		else if (ShowDeformed)
		{
			double num8 = ActualHeight - 36.0;
			dc.DrawRoundedRectangle(Kleuren.B("#ffffff", 0.93), Kleuren.P(Kleuren.B("#d9dee5"), 1.0), new Rect(num2 - 2.0, num8 - 4.0, 330.0, 28.0), 8.0, 8.0);
			TekenDoorbuigRegel(dc, new Point(num2 + 10.0, num8));
		}
	}

	private void TekenDoorbuigRegel(DrawingContext dc, Point p)
	{
		Dictionary<string, Vec3> dictionary = Result?.Displacements;
		if (dictionary != null && dictionary.Count > 0)
		{
			double num = dictionary.Values.Max((Vec3 v) => v.Length);
			double value = DeformFactor / Math.Max(DeformPhase, 1E-09);
			dc.DrawLine(Kleuren.OrigineelPen, new Point(p.X, p.Y + 8.0), new Point(p.X + 24.0, p.Y + 8.0));
			dc.DrawText(Tekst($"undeformed      deformed × {value:0}   (max. {num * 1000.0:0.00} mm)", 11.0, Kleuren.Tekst), new Point(p.X + 30.0, p.Y));
		}
	}
}
