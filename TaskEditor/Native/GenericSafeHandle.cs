using System;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

internal class GenericSafeHandle(IntPtr ptr, GenericSafeHandle.HandleCloser closeMethod, bool ownsHandle = true) : SafeHandle(ptr, ownsHandle)
{
	private readonly HandleCloser closeMethod = closeMethod ?? throw new ArgumentNullException(nameof(closeMethod));

	public delegate bool HandleCloser(IntPtr ptr);

	public override bool IsInvalid => handle == IntPtr.Zero;

	public static implicit operator IntPtr(GenericSafeHandle h) => h.DangerousGetHandle();

	protected override bool ReleaseHandle() => IsInvalid || closeMethod(handle);
}