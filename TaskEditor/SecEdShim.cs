using System;
using System.Reflection;
using System.Security.AccessControl;

namespace Microsoft.Win32.TaskScheduler;

internal class SecEdShim
{
	private static readonly Type dlgType;
	private static readonly MethodInfo initMI;
	private static readonly MethodInfo init2MI;
	private static readonly MethodInfo showDlgMI;
	private static readonly PropertyInfo sddlPI;
	private readonly object dlg;

	static SecEdShim()
	{
		try
		{
			dlgType = ReflectionHelper.LoadType("Community.Windows.Forms.AccessControlEditorDialog", "SecurityEditor.dll");
			if (dlgType != null)
			{
				initMI = dlgType.GetMethod("Initialize", [typeof(object)]);
				init2MI = dlgType.GetMethod("Initialize", [typeof(string), typeof(string), typeof(bool), typeof(ResourceType), typeof(byte[]), typeof(string)]);
				showDlgMI = dlgType.GetMethod("ShowDialog", [typeof(System.Windows.Forms.IWin32Window)]);
				sddlPI = dlgType.GetProperty("SDDL", typeof(string));
			}
		}
		catch { dlgType = null; }
		if (dlgType != null && (initMI == null || showDlgMI == null || sddlPI == null))
			dlgType = null;
	}

	private SecEdShim() => dlg = Activator.CreateInstance(dlgType);

	public string SecurityDescriptorSddlForm => sddlPI.GetValue(dlg, null).ToString();

	public void Initialize(object taskObj) => initMI.Invoke(dlg, [taskObj]);

	public void Initialize(string displayName, bool isContainer, string targetServer, TaskSecurity taskSecurity)
	{
		ResourceType rt = (ResourceType)99;
		init2MI.Invoke(dlg, [displayName, displayName, isContainer, rt, taskSecurity.GetSecurityDescriptorBinaryForm(), targetServer]);
	}

	public System.Windows.Forms.DialogResult ShowDialog(System.Windows.Forms.IWin32Window owner) => (System.Windows.Forms.DialogResult)showDlgMI.Invoke(dlg, [owner]);

	public static SecEdShim GetNew() => dlgType != null ? new SecEdShim() : null;

	public static bool IsValid => dlgType != null;
}
