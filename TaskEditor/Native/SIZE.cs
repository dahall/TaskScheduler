using System.Drawing;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

internal static partial class NativeMethods
{
	[StructLayout(LayoutKind.Sequential)]
	public struct SIZE(int w, int h)
	{
		public int width = w;
		public int height = h;

		public Size ToSize() => this;

		public static implicit operator Size(SIZE s) => new(s.width, s.height);

		public static implicit operator SIZE(Size s) => new(s.Width, s.Height);
	}
}
