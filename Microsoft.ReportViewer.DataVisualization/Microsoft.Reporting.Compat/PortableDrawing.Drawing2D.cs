using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Drawing.Drawing2D;

namespace System.Drawing.Drawing2D
{
	public enum SmoothingMode
	{
		Invalid = -1,
		Default = 0,
		HighSpeed = 1,
		HighQuality = 2,
		None = 3,
		AntiAlias = 4
	}

	public enum LineCap
	{
		Flat = 0,
		Square = 1,
		Round = 2,
		Triangle = 3,
		NoAnchor = 16,
		SquareAnchor = 17,
		RoundAnchor = 18,
		DiamondAnchor = 19,
		ArrowAnchor = 20,
		Custom = 255,
		AnchorMask = 240
	}

	public enum DashCap
	{
		Flat = 0,
		Round = 2,
		Triangle = 3
	}

	public enum DashStyle
	{
		Solid = 0,
		Dash = 1,
		Dot = 2,
		DashDot = 3,
		DashDotDot = 4,
		Custom = 5
	}

	public enum LineJoin
	{
		Miter = 0,
		Bevel = 1,
		Round = 2,
		MiterClipped = 3
	}

	public enum PenAlignment
	{
		Center = 0,
		Inset = 1,
		Outset = 2,
		Left = 3,
		Right = 4
	}

		public enum PathPointType
	{
		Start = 0,
		Line = 1,
		Bezier = 3,
		PathTypeMask = 7,
		DashMode = 16,
		PathMarker = 32,
		CloseSubpath = 128
	}

	public enum FillMode
	{
		Alternate = 0,
		Winding = 1
	}

	public enum HatchStyle
	{
		Horizontal = 0,
		Min = 0,
		Vertical = 1,
		ForwardDiagonal = 2,
		BackwardDiagonal = 3,
		Cross = 4,
		LargeGrid = 4,
		Max = 4,
		DiagonalCross = 5,
		Percent05 = 6,
		Percent10 = 7,
		Percent20 = 8,
		Percent25 = 9,
		Percent30 = 10,
		Percent40 = 11,
		Percent50 = 12,
		Percent60 = 13,
		Percent70 = 14,
		Percent75 = 15,
		Percent80 = 16,
		Percent90 = 17,
		LightDownwardDiagonal = 18,
		LightUpwardDiagonal = 19,
		DarkDownwardDiagonal = 20,
		DarkUpwardDiagonal = 21,
		WideDownwardDiagonal = 22,
		WideUpwardDiagonal = 23,
		LightVertical = 24,
		LightHorizontal = 25,
		NarrowVertical = 26,
		NarrowHorizontal = 27,
		DarkVertical = 28,
		DarkHorizontal = 29,
		DashedDownwardDiagonal = 30,
		DashedUpwardDiagonal = 31,
		DashedHorizontal = 32,
		DashedVertical = 33,
		SmallConfetti = 34,
		LargeConfetti = 35,
		ZigZag = 36,
		Wave = 37,
		DiagonalBrick = 38,
		HorizontalBrick = 39,
		Weave = 40,
		Plaid = 41,
		Divot = 42,
		DottedGrid = 43,
		DottedDiamond = 44,
		Shingle = 45,
		Trellis = 46,
		Sphere = 47,
		SmallGrid = 48,
		SmallCheckerBoard = 49,
		LargeCheckerBoard = 50,
		OutlinedDiamond = 51,
		SolidDiamond = 52
	}

	public enum WrapMode
	{
		Tile = 0,
		TileFlipX = 1,
		TileFlipY = 2,
		TileFlipXY = 3,
		Clamp = 4
	}

	public enum MatrixOrder
	{
		Prepend = 0,
		Append = 1
	}

	public enum CombineMode
	{
		Replace = 0,
		Intersect = 1,
		Union = 2,
		Xor = 3,
		Exclude = 4,
		Complement = 5
	}

	public enum CompositingMode
	{
		SourceOver = 0,
		SourceCopy = 1
	}

	public enum CompositingQuality
	{
		Invalid = -1,
		Default = 0,
		HighSpeed = 1,
		HighQuality = 2,
		GammaCorrected = 3,
		AssumeLinear = 4,
		AssumeValid = 5
	}

	public enum InterpolationMode
	{
		Invalid = -1,
		Default = 0,
		Low = 1,
		High = 2,
		Bilinear = 3,
		Bicubic = 4,
		NearestNeighbor = 5,
		HighQualityBilinear = 6,
		HighQualityBicubic = 7
	}

	public enum PixelOffsetMode
	{
		Invalid = -1,
		Default = 0,
		HighSpeed = 1,
		HighQuality = 2,
		None = 3,
		Half = 4
	}

	public sealed class Blend
	{
		public float[] Factors { get; set; }
		public float[] Positions { get; set; }

		public Blend()
		{
			Factors = new float[1];
			Positions = new float[1];
		}

		public Blend(int count)
		{
			Factors = new float[count];
			Positions = new float[count];
		}
	}

	public sealed class ColorBlend
	{
		public Color[] Colors { get; set; }
		public float[] Positions { get; set; }

		public ColorBlend()
		{
			Colors = new Color[1];
			Positions = new float[1];
		}

		public ColorBlend(int count)
		{
			Colors = new Color[count];
			Positions = new float[count];
		}
	}

	public sealed class Matrix : IDisposable, ICloneable
	{
		private Matrix3x2 value;

		public Matrix()
		{
			value = Matrix3x2.Identity;
		}

		public Matrix(RectangleF rect, PointF[] plgpts)
			: this()
		{
			if (plgpts != null && plgpts.Length >= 3)
			{
				value = new Matrix3x2(plgpts[1].X - plgpts[0].X, plgpts[1].Y - plgpts[0].Y, plgpts[2].X - plgpts[0].X, plgpts[2].Y - plgpts[0].Y, plgpts[0].X, plgpts[0].Y);
			}
		}

		public Matrix(float m11, float m12, float m21, float m22, float dx, float dy)
		{
			value = new Matrix3x2(m11, m12, m21, m22, dx, dy);
		}

		internal Matrix(Matrix3x2 value)
		{
			this.value = value;
		}

		public float[] Elements => new[] { value.M11, value.M12, value.M21, value.M22, value.M31, value.M32 };

		public bool IsIdentity => value.IsIdentity;

		public bool IsInvertible => Matrix3x2.Invert(value, out _);

		public float OffsetX => value.M31;

		public float OffsetY => value.M32;

		internal Matrix3x2 ToMatrix3x2() => value;

		public void Reset()
		{
			value = Matrix3x2.Identity;
		}

		public Matrix Clone() => new Matrix(value);

		public object Clone(object dummy) => Clone();

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public bool Invert()
		{
			if (!Matrix3x2.Invert(value, out Matrix3x2 inverted))
			{
				return false;
			}
			value = inverted;
			return true;
		}

		public void Multiply(Matrix matrix)
		{
			Multiply(matrix, MatrixOrder.Prepend);
		}

		public void Multiply(Matrix matrix, MatrixOrder order)
		{
			if (matrix == null)
			{
				return;
			}
			value = order == MatrixOrder.Append ? value * matrix.value : matrix.value * value;
		}

		public void Rotate(float angle)
		{
			Rotate(angle, MatrixOrder.Prepend);
		}

		public void Rotate(float angle, MatrixOrder order)
		{
			float radians = angle * (float)Math.PI / 180f;
			float cos = (float)Math.Cos(radians);
			float sin = (float)Math.Sin(radians);
			Multiply(new Matrix(cos, sin, -sin, cos, 0f, 0f), order);
		}

		public void RotateAt(float angle, PointF point)
		{
			RotateAt(angle, point, MatrixOrder.Prepend);
		}

		public void RotateAt(float angle, PointF point, MatrixOrder order)
		{
			float radians = angle * (float)Math.PI / 180f;
			Matrix3x2 op = Matrix3x2.CreateRotation(radians, new Vector2(point.X, point.Y));
			value = order == MatrixOrder.Append ? value * op : op * value;
		}

		public void Scale(float scaleX, float scaleY)
		{
			Scale(scaleX, scaleY, MatrixOrder.Prepend);
		}

		public void Scale(float scaleX, float scaleY, MatrixOrder order)
		{
			Multiply(new Matrix(scaleX, 0f, 0f, scaleY, 0f, 0f), order);
		}

		public void Shear(float shearX, float shearY)
		{
			Shear(shearX, shearY, MatrixOrder.Prepend);
		}

		public void Shear(float shearX, float shearY, MatrixOrder order)
		{
			Multiply(new Matrix(1f, shearY, shearX, 1f, 0f, 0f), order);
		}

		public void Translate(float offsetX, float offsetY)
		{
			Translate(offsetX, offsetY, MatrixOrder.Prepend);
		}

		public void Translate(float offsetX, float offsetY, MatrixOrder order)
		{
			Multiply(new Matrix(1f, 0f, 0f, 1f, offsetX, offsetY), order);
		}

		public void VectorTransformPoints(PointF[] pts) => TransformPoints(pts);

		public void TransformPoints(PointF[] pts)
		{
			if (pts == null)
			{
				return;
			}
			for (int i = 0; i < pts.Length; i++)
			{
				PointF p = pts[i];
				pts[i] = new PointF(p.X * value.M11 + p.Y * value.M21 + value.M31, p.X * value.M12 + p.Y * value.M22 + value.M32);
			}
		}

		public void TransformVectors(PointF[] pts)
		{
			if (pts == null)
			{
				return;
			}
			for (int i = 0; i < pts.Length; i++)
			{
				PointF p = pts[i];
				pts[i] = new PointF(p.X * value.M11 + p.Y * value.M21, p.X * value.M12 + p.Y * value.M22);
			}
		}

		internal static Matrix FromMatrix3x2(Matrix3x2 matrix) => new Matrix(matrix);

		public override bool Equals(object obj) => obj is Matrix other && value.Equals(other.value);

		public override int GetHashCode() => value.GetHashCode();
	}

	public sealed class GraphicsState
	{
	}

	public class CustomLineCap : IDisposable, ICloneable
	{
		public CustomLineCap()
		{
		}

		public CustomLineCap(GraphicsPath fillPath, GraphicsPath strokePath)
		{
		}

		public void SetStrokeCaps(LineCap startCap, LineCap endCap)
		{
		}

		public CustomLineCap Clone() => new CustomLineCap();

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}
	}

	public sealed class AdjustableArrowCap : CustomLineCap
	{
		public float Width { get; set; }
		public float Height { get; set; }
		public bool Filled { get; set; }
		public float MiddleInset { get; set; }

		public AdjustableArrowCap(float width, float height)
			: base()
		{
			Width = width;
			Height = height;
		}

		public AdjustableArrowCap(float width, float height, bool isFilled)
			: this(width, height)
		{
			Filled = isFilled;
		}
	}

	public sealed class GraphicsPath : IDisposable, ICloneable
	{
		private readonly List<PointF> points = new List<PointF>();
		private readonly List<byte> types = new List<byte>();
		private bool figureOpen;

		private const byte TypeMask = 0x07;
		private const byte CloseBit = 0x80;

		public FillMode FillMode { get; set; }

		public PointF[] PathPoints => points.ToArray();

		public byte[] PathTypes => types.ToArray();

		public int PointCount => points.Count;

		public GraphicsPath()
		{
		}

		public GraphicsPath(FillMode fillMode)
		{
			FillMode = fillMode;
		}

		public GraphicsPath(Point[] pts, byte[] types)
		{
			if (pts != null)
			{
				for (int i = 0; i < pts.Length; i++)
				{
					points.Add(new PointF(pts[i].X, pts[i].Y));
					this.types.Add(types != null && i < types.Length ? types[i] : (byte)(i == 0 ? PathPointType.Start : PathPointType.Line));
				}
				figureOpen = points.Count > 0 && (this.types[this.types.Count - 1] & CloseBit) == 0;
			}
		}

		public GraphicsPath(PointF[] pts, byte[] types)
		{
			if (pts != null)
			{
				for (int i = 0; i < pts.Length; i++)
				{
					points.Add(pts[i]);
					this.types.Add(types != null && i < types.Length ? types[i] : (byte)(i == 0 ? PathPointType.Start : PathPointType.Line));
				}
				figureOpen = points.Count > 0 && (this.types[this.types.Count - 1] & CloseBit) == 0;
			}
		}

		public GraphicsPath(Point[] pts, byte[] types, FillMode fillMode)
			: this(pts, types)
		{
			FillMode = fillMode;
		}

		public GraphicsPath(PointF[] pts, byte[] types, FillMode fillMode)
			: this(pts, types)
		{
			FillMode = fillMode;
		}

		private void StartNewFigure(PointF p)
		{
			points.Add(p);
			types.Add((byte)PathPointType.Start);
			figureOpen = true;
		}

		private void AddLinePoint(PointF p)
		{
			points.Add(p);
			types.Add((byte)PathPointType.Line);
		}

		private void EnsureCurrentPoint(PointF p)
		{
			if (!figureOpen || points.Count == 0)
			{
				StartNewFigure(p);
			}
			else if (points[points.Count - 1] != p)
			{
				AddLinePoint(p);
			}
		}

		private void AddBezierPoint(PointF p)
		{
			points.Add(p);
			types.Add((byte)PathPointType.Bezier);
		}

		private void AddLineCore(PointF p1, PointF p2)
		{
			EnsureCurrentPoint(p1);
			AddLinePoint(p2);
		}

		public void AddLine(PointF pt1, PointF pt2) => AddLineCore(pt1, pt2);

		public void AddLine(int x1, int y1, int x2, int y2) => AddLineCore(new PointF(x1, y1), new PointF(x2, y2));

		public void AddLine(float x1, float y1, float x2, float y2) => AddLineCore(new PointF(x1, y1), new PointF(x2, y2));

		public void AddLines(PointF[] points)
		{
			if (points == null || points.Length == 0)
			{
				return;
			}
			EnsureCurrentPoint(points[0]);
			for (int i = 1; i < points.Length; i++)
			{
				AddLinePoint(points[i]);
			}
		}

		public void AddLines(Point[] points)
		{
			if (points != null)
			{
				AddLines(points.Select(p => new PointF(p.X, p.Y)).ToArray());
			}
		}

		private void AddArcCore(float x, float y, float width, float height, float startAngle, float sweepAngle, bool connect)
		{
			if (width <= 0f || height <= 0f || sweepAngle == 0f)
			{
				return;
			}
			int segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweepAngle) / 90f));
			double startRad = startAngle * Math.PI / 180.0;
			double sweepRad = sweepAngle * Math.PI / 180.0;
			float rx = width / 2f;
			float ry = height / 2f;
			float cx = x + rx;
			float cy = y + ry;
			PointF start = new PointF(cx + (float)Math.Cos(startRad) * rx, cy + (float)Math.Sin(startRad) * ry);
			if (connect && figureOpen)
			{
				EnsureCurrentPoint(start);
			}
			else
			{
				StartNewFigure(start);
			}
			double delta = sweepRad / segments;
			double k = 4.0 / 3.0 * Math.Tan(delta / 4.0);
			double angle = startRad;
			for (int i = 0; i < segments; i++)
			{
				double nextAngle = angle + delta;
				float cos1 = (float)Math.Cos(angle);
				float sin1 = (float)Math.Sin(angle);
				float cos2 = (float)Math.Cos(nextAngle);
				float sin2 = (float)Math.Sin(nextAngle);
				PointF c1 = new PointF(cx + (cos1 - (float)k * sin1) * rx, cy + (sin1 + (float)k * cos1) * ry);
				PointF c2 = new PointF(cx + (cos2 + (float)k * sin2) * rx, cy + (sin2 - (float)k * cos2) * ry);
				PointF end = new PointF(cx + cos2 * rx, cy + sin2 * ry);
				AddBezierPoint(c1);
				AddBezierPoint(c2);
				AddBezierPoint(end);
				angle = nextAngle;
			}
		}

		public void AddArc(float x, float y, float width, float height, float startAngle, float sweepAngle)
		{
			AddArcCore(x, y, width, height, startAngle, sweepAngle, connect: true);
		}

		public void AddArc(RectangleF rect, float startAngle, float sweepAngle) => AddArc(rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);

		public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4)
		{
			AddBezier(new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3), new PointF(x4, y4));
		}

		public void AddBezier(PointF pt1, PointF pt2, PointF pt3, PointF pt4)
		{
			EnsureCurrentPoint(pt1);
			AddBezierPoint(pt2);
			AddBezierPoint(pt3);
			AddBezierPoint(pt4);
		}

		public void AddBezier(Point pt1, Point pt2, Point pt3, Point pt4) => AddBezier(new PointF(pt1.X, pt1.Y), new PointF(pt2.X, pt2.Y), new PointF(pt3.X, pt3.Y), new PointF(pt4.X, pt4.Y));

		public void AddBeziers(PointF[] points)
		{
			if (points == null)
			{
				return;
			}
			for (int i = 0; i + 3 < points.Length; i += 3)
			{
				AddBezier(points[i], points[i + 1], points[i + 2], points[i + 3]);
			}
		}

		public void AddCurve(PointF[] pts, float tension)
		{
			if (pts != null)
			{
				AddCurve(pts, 0, Math.Max(0, pts.Length - 1), tension);
			}
		}

		public void AddCurve(PointF[] pts, int offset, int numberOfSegments, float tension)
		{
			if (pts == null || numberOfSegments <= 0 || offset < 0 || offset >= pts.Length)
			{
				return;
			}
			int end = Math.Min(pts.Length - 1, offset + numberOfSegments);
			EnsureCurrentPoint(pts[offset]);
			for (int i = offset; i < end; i++)
			{
				PointF p0 = i > offset ? pts[i - 1] : pts[i];
				PointF p1 = pts[i];
				PointF p2 = pts[i + 1];
				PointF p3 = i + 2 <= end ? pts[i + 2] : pts[i + 1];
				float factor = Math.Max(0f, tension) / 3f;
				PointF c1 = new PointF(p1.X + (p2.X - p0.X) * factor, p1.Y + (p2.Y - p0.Y) * factor);
				PointF c2 = new PointF(p2.X - (p3.X - p1.X) * factor, p2.Y - (p3.Y - p1.Y) * factor);
				AddBezierPoint(c1);
				AddBezierPoint(c2);
				AddBezierPoint(p2);
			}
		}

		public void AddClosedCurve(PointF[] points) => AddClosedCurve(points, 0.5f);

		public void AddClosedCurve(PointF[] points, float tension)
		{
			if (points == null || points.Length == 0)
			{
				return;
			}
			PointF[] closed = new PointF[points.Length + 1];
			Array.Copy(points, closed, points.Length);
			closed[points.Length] = points[0];
			AddCurve(closed, 0, closed.Length - 1, tension);
			CloseFigure();
		}

		public void AddEllipse(float x, float y, float width, float height)
		{
			AddArcCore(x, y, width, height, 0f, 360f, connect: false);
			CloseFigure();
		}

		public void AddEllipse(RectangleF rect) => AddEllipse(rect.X, rect.Y, rect.Width, rect.Height);

		public void AddRectangle(RectangleF rect)
		{
			StartNewFigure(new PointF(rect.Left, rect.Top));
			AddLinePoint(new PointF(rect.Right, rect.Top));
			AddLinePoint(new PointF(rect.Right, rect.Bottom));
			AddLinePoint(new PointF(rect.Left, rect.Bottom));
			CloseFigure();
		}

		public void AddRectangle(Rectangle rect) => AddRectangle(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

		public void AddPolygon(PointF[] pts)
		{
			if (pts == null || pts.Length == 0)
			{
				return;
			}
			StartNewFigure(pts[0]);
			for (int i = 1; i < pts.Length; i++)
			{
				AddLinePoint(pts[i]);
			}
			CloseFigure();
		}

		public void AddPolygon(Point[] pts)
		{
			if (pts != null)
			{
				AddPolygon(pts.Select(p => new PointF(p.X, p.Y)).ToArray());
			}
		}

		public void AddPie(float x, float y, float width, float height, float startAngle, float sweepAngle)
		{
			float cx = x + width / 2f;
			float cy = y + height / 2f;
			float startRad = startAngle * (float)Math.PI / 180f;
			PointF arcStart = new PointF(cx + (float)Math.Cos(startRad) * width / 2f, cy + (float)Math.Sin(startRad) * height / 2f);
			StartNewFigure(new PointF(cx, cy));
			AddLinePoint(arcStart);
			int segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweepAngle) / 90f));
			double delta = sweepAngle * Math.PI / 180.0 / segments;
			double k = 4.0 / 3.0 * Math.Tan(delta / 4.0);
			double angle = startRad;
			float rx = width / 2f;
			float ry = height / 2f;
			for (int i = 0; i < segments; i++)
			{
				double nextAngle = angle + delta;
				float cos1 = (float)Math.Cos(angle);
				float sin1 = (float)Math.Sin(angle);
				float cos2 = (float)Math.Cos(nextAngle);
				float sin2 = (float)Math.Sin(nextAngle);
				AddBezierPoint(new PointF(cx + (cos1 - (float)k * sin1) * rx, cy + (sin1 + (float)k * cos1) * ry));
				AddBezierPoint(new PointF(cx + (cos2 + (float)k * sin2) * rx, cy + (sin2 - (float)k * cos2) * ry));
				AddBezierPoint(new PointF(cx + cos2 * rx, cy + sin2 * ry));
				angle = nextAngle;
			}
			CloseFigure();
		}

		public void AddPath(GraphicsPath addingPath, bool connect)
		{
			if (addingPath == null || addingPath.points.Count == 0)
			{
				return;
			}
			if (connect && figureOpen)
			{
				EnsureCurrentPoint(addingPath.points[0]);
				for (int i = 1; i < addingPath.points.Count; i++)
				{
					points.Add(addingPath.points[i]);
					types.Add(addingPath.types[i]);
				}
			}
			else
			{
				points.AddRange(addingPath.points);
				types.AddRange(addingPath.types);
			}
			figureOpen = points.Count > 0 && (types[types.Count - 1] & CloseBit) == 0;
		}

		public void AddString(string text, FontFamily family, int style, float emSize, PointF origin, StringFormat format)
		{
		}

		public void AddString(string text, FontFamily family, int style, float emSize, RectangleF layoutRect, StringFormat format)
		{
		}

		public void StartFigure()
		{
			if (points.Count > 0)
			{
				figureOpen = false;
			}
		}

		public void CloseFigure()
		{
			if (points.Count > 0)
			{
				types[types.Count - 1] |= CloseBit;
			}
			figureOpen = false;
		}

		public void CloseAllFigures()
		{
			for (int i = 0; i < types.Count; i++)
			{
				bool isLastOfFigure = i == types.Count - 1 || (types[i + 1] & TypeMask) == (byte)PathPointType.Start;
				if (isLastOfFigure)
				{
					types[i] |= CloseBit;
				}
			}
			figureOpen = false;
		}

		public void Flatten()
		{
		}

		public void Flatten(Matrix matrix)
		{
			if (matrix != null)
			{
				Transform(matrix);
			}
		}

		public void Flatten(Matrix matrix, float flatness)
		{
			Flatten(matrix);
		}

		public void Widen(Pen pen)
		{
		}

		public void Widen(Pen pen, Matrix matrix)
		{
			if (matrix != null)
			{
				Transform(matrix);
			}
		}

		public void Widen(Pen pen, Matrix matrix, float flatness)
		{
			Widen(pen, matrix);
		}

		public void Reverse()
		{
			points.Reverse();
			byte oldLast = types[types.Count - 1];
			types.Reverse();
			types[0] = (byte)((types[0] & TypeMask) == (byte)PathPointType.Start ? (byte)PathPointType.Start : types[0]);
			if ((oldLast & CloseBit) != 0)
			{
				types[types.Count - 1] |= CloseBit;
			}
		}

		public void SetMarkers()
		{
			for (int i = 0; i < types.Count; i++)
			{
				if ((types[i] & TypeMask) == (byte)PathPointType.Start)
				{
					types[i] |= (byte)PathPointType.PathMarker;
				}
			}
		}

		public void Transform(Matrix matrix)
		{
			if (matrix != null)
			{
				PointF[] pts = points.ToArray();
				matrix.TransformPoints(pts);
				points.Clear();
				points.AddRange(pts);
			}
		}

		public void Transform(Matrix3x2 matrix)
		{
			for (int i = 0; i < points.Count; i++)
			{
				PointF p = points[i];
				points[i] = new PointF(p.X * matrix.M11 + p.Y * matrix.M21 + matrix.M31, p.X * matrix.M12 + p.Y * matrix.M22 + matrix.M32);
			}
		}

		private List<PointF> SampleOutline()
		{
			List<PointF> result = new List<PointF>();
			int i = 0;
			while (i < points.Count)
			{
				if ((types[i] & TypeMask) != (byte)PathPointType.Start)
				{
					i++;
					continue;
				}
				PointF current = points[i];
				result.Add(current);
				i++;
				while (i < points.Count && (types[i] & TypeMask) != (byte)PathPointType.Start)
				{
					byte kind = (byte)(types[i] & TypeMask);
					if (kind == (byte)PathPointType.Bezier && i + 2 < points.Count)
					{
						PointF p1 = points[i];
						PointF p2 = points[i + 1];
						PointF p3 = points[i + 2];
						for (int s = 1; s <= 64; s++)
						{
							float t = s / 64f;
							float u = 1f - t;
							result.Add(new PointF(
								u * u * u * current.X + 3 * u * u * t * p1.X + 3 * u * t * t * p2.X + t * t * t * p3.X,
								u * u * u * current.Y + 3 * u * u * t * p1.Y + 3 * u * t * t * p2.Y + t * t * t * p3.Y));
						}
						current = p3;
						i += 3;
					}
					else
					{
						current = points[i];
						result.Add(current);
						i++;
					}
				}
			}
			return result;
		}

		public RectangleF GetBounds() => GetBounds((Matrix)null);

		public RectangleF GetBounds(Matrix matrix)
		{
			if (points.Count == 0)
			{
				return RectangleF.Empty;
			}
			float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
			foreach (PointF point in points)
			{
				PointF p = point;
				if (matrix != null)
				{
					PointF[] temp = { p };
					matrix.TransformPoints(temp);
					p = temp[0];
				}
				minX = Math.Min(minX, p.X);
				minY = Math.Min(minY, p.Y);
				maxX = Math.Max(maxX, p.X);
				maxY = Math.Max(maxY, p.Y);
			}
			return new RectangleF(minX, minY, maxX - minX, maxY - minY);
		}

		public RectangleF GetBounds(Matrix3x2 matrix)
		{
			if (points.Count == 0)
			{
				return RectangleF.Empty;
			}
			float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
			foreach (PointF point in points)
			{
				PointF p = new PointF(point.X * matrix.M11 + point.Y * matrix.M21 + matrix.M31, point.X * matrix.M12 + point.Y * matrix.M22 + matrix.M32);
				minX = Math.Min(minX, p.X);
				minY = Math.Min(minY, p.Y);
				maxX = Math.Max(maxX, p.X);
				maxY = Math.Max(maxY, p.Y);
			}
			return new RectangleF(minX, minY, maxX - minX, maxY - minY);
		}
		private static bool PointInPolygon(List<PointF> poly, PointF point)
		{
			if (poly == null || poly.Count < 3)
			{
				return false;
			}
			bool inside = false;
			int j = poly.Count - 1;
			for (int i = 0; i < poly.Count; i++)
			{
				PointF pi = poly[i];
				PointF pj = poly[j];
				if (((pi.Y > point.Y) != (pj.Y > point.Y)) && (point.X < (pj.X - pi.X) * (point.Y - pi.Y) / (pj.Y - pi.Y + 1e-12f) + pi.X))
				{
					inside = !inside;
				}
				j = i;
			}
			return inside;
		}

		public bool IsVisible(PointF point)
		{
			List<PointF> sampled = SampleOutline();
			if (sampleOutlineCountPoints(sampled) == 0)
			{
				return false;
			}
			return PointInPolygon(sampled, point);
		}

		private static int sampleOutlineCountPoints(List<PointF> points) => points?.Count ?? 0;

		public bool IsVisible(float x, float y) => IsVisible(new PointF(x, y));

		public bool IsOutlineVisible(PointF point, Pen pen)
		{
			List<PointF> sampled = SampleOutline();
			float halfWidth = Math.Max(1f, (pen?.Width ?? 1f) / 2f + 1f);
			for (int i = 1; i < sampled.Count; i++)
			{
				if (DistanceToSegment(point, sampled[i - 1], sampled[i]) <= halfWidth)
				{
					return true;
				}
			}
			return false;
		}

		private static float DistanceToSegment(PointF p, PointF a, PointF b)
		{
			float dx = b.X - a.X;
			float dy = b.Y - a.Y;
			float lengthSquared = dx * dx + dy * dy;
			if (lengthSquared <= 1e-12f)
			{
				return (float)Math.Sqrt((p.X - a.X) * (p.X - a.X) + (p.Y - a.Y) * (p.Y - a.Y));
			}
			float t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared, 0f, 1f);
			float projX = a.X + t * dx;
			float projY = a.Y + t * dy;
			return (float)Math.Sqrt((p.X - projX) * (p.X - projX) + (p.Y - projY) * (p.Y - projY));
		}

		public bool IsOutlineVisible(float x, float y, Pen pen) => IsOutlineVisible(new PointF(x, y), pen);

		public void Reset()
		{
			points.Clear();
			types.Clear();
			figureOpen = false;
		}

		public GraphicsPath Clone()
		{
			GraphicsPath clone = new GraphicsPath(FillMode);
			clone.points.AddRange(points);
			clone.types.AddRange(types);
			clone.figureOpen = figureOpen;
			return clone;
		}

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		internal IEnumerable<PointF> Points => points;
	}

}

namespace System.Drawing
{
	public sealed class GraphicsPathIterator : IDisposable
	{
		private readonly GraphicsPath path;
		private int index;

		public GraphicsPathIterator(GraphicsPath path)
		{
			this.path = path;
		}

		public int SubpathCount => Math.Max(0, path?.PointCount ?? 0) == 0 ? 0 : 1;

		public int NextMarker(GraphicsPath graphicsPath)
		{
			if (path == null || index > 0)
			{
				return 0;
			}
			index++;
			graphicsPath?.AddPath(path, connect: false);
			return path.PointCount;
		}

		public void Dispose()
		{
		}
	}

	public sealed class Region : IDisposable, ICloneable
	{
		private readonly List<GraphicsPath> paths = new List<GraphicsPath>();

		public Region()
		{
		}

		public Region(RectangleF rect)
		{
			GraphicsPath path = new GraphicsPath();
			path.AddRectangle(rect);
			paths.Add(path);
		}

		public Region(Rectangle rect)
			: this(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height))
		{
		}

		public Region(GraphicsPath path)
		{
			if (path != null)
			{
				paths.Add(path.Clone());
			}
		}

		public Region Clone()
		{
			Region region = new Region();
			foreach (GraphicsPath path in paths)
			{
				region.paths.Add(path.Clone());
			}
			return region;
		}

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public void MakeEmpty()
		{
			paths.Clear();
		}

		public void MakeInfinite()
		{
		}

		public bool IsEmpty(Graphics graphics) => paths.Count == 0;

		public bool IsInfinite(Graphics graphics) => false;

		public RectangleF GetBounds(Graphics graphics)
		{
			if (paths.Count == 0)
			{
				return RectangleF.Empty;
			}
			RectangleF bounds = paths[0].GetBounds();
			for (int i = 1; i < paths.Count; i++)
			{
				bounds = RectangleF.Union(bounds, paths[i].GetBounds());
			}
			return bounds;
		}

		public void Intersect(GraphicsPath path) => paths.Clear();
		public void Intersect(RectangleF rect) => paths.Clear();
		public void Intersect(Rectangle rect) => Intersect(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));
		public void Intersect(Region region) => paths.Clear();
		public void Union(GraphicsPath path) { if (path != null) paths.Add(path.Clone()); }
		public void Union(RectangleF rect) { GraphicsPath p = new GraphicsPath(); p.AddRectangle(rect); paths.Add(p); }
		public void Union(Region region) { if (region != null) foreach (GraphicsPath p in region.paths) paths.Add(p.Clone()); }
		public void Exclude(GraphicsPath path) => paths.Clear();
		public void Exclude(RectangleF rect) => paths.Clear();
		public void Exclude(Region region) => paths.Clear();
		public void Complement(GraphicsPath path) => paths.Clear();
		public void Complement(RectangleF rect) => paths.Clear();
		public void Complement(Region region) => paths.Clear();
		public void Xor(GraphicsPath path) => paths.Clear();
		public void Xor(RectangleF rect) => paths.Clear();
		public void Xor(Region region) => paths.Clear();
		public void Translate(float dx, float dy) => Transform(new Matrix(1, 0, 0, 1, dx, dy));
		public void Translate(int dx, int dy) => Translate((float)dx, (float)dy);
		public void Transform(Matrix matrix) { if (matrix != null) foreach (GraphicsPath path in paths) path.Transform(matrix); }
		public bool Equals(Region region, Graphics graphics) => region == this;
		public GraphicsPath[] GetRegionScans(Matrix matrix) => paths.ToArray();
	}
}
