using System.Runtime.InteropServices;

namespace Microsoft.Win32;

internal static partial class NativeMethods
{
	[StructLayout(LayoutKind.Sequential)]
	public struct RECT(int left, int top, int right, int bottom)
	{
		public int Left = left, Top = top, Right = right, Bottom = bottom;

		public RECT(System.Drawing.Rectangle r)
			: this(r.Left, r.Top, r.Right, r.Bottom)
		{
		}

		public int X
		{
			get => Left;
			set { Right -= Left - value; Left = value; }
		}

		public int Y
		{
			get => Top;
			set { Bottom -= Top - value; Top = value; }
		}

		public int Height
		{
			get => Bottom - Top; set => Bottom = value + Top;
		}

		public int Width
		{
			get => Right - Left; set => Right = value + Left;
		}

		public System.Drawing.Point Location
		{
			get => new(Left, Top);
			set { X = value.X; Y = value.Y; }
		}

		public System.Drawing.Size Size
		{
			get => new(Width, Height);
			set { Width = value.Width; Height = value.Height; }
		}

		public static implicit operator System.Drawing.Rectangle(RECT r) => new(r.Left, r.Top, r.Width, r.Height);

		public static implicit operator RECT(System.Drawing.Rectangle r) => new(r);

		public static bool operator ==(RECT r1, RECT r2) => r1.Equals(r2);

		public static bool operator !=(RECT r1, RECT r2) => !r1.Equals(r2);

		public bool Equals(RECT r) => r.Left == Left && r.Top == Top && r.Right == Right && r.Bottom == Bottom;

		public override bool Equals(object obj)
		{
			if (obj is RECT r)
				return Equals(r);
			else if (obj is System.Drawing.Rectangle dr)
				return Equals(new RECT(dr));
			return false;
		}

		public override int GetHashCode() => ((System.Drawing.Rectangle)this).GetHashCode();

		public override string ToString() => $"{{Left={Left},Top={Top},Right={Right},Bottom={Bottom}}}";
	}
}