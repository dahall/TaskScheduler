using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Principal;
using System.Windows.Forms;
using Tulpep.ActiveDirectoryObjectPicker;

namespace Microsoft.Win32.TaskScheduler;

internal static class HelperMethods
{
	public static bool SelectAccount(IWin32Window parent, string targetComputerName, ref string acctName, out bool isGroup, out bool isService, out string sid)
	{
		const Locations defLoc = Locations.EnterpriseDomain | Locations.ExternalDomain | Locations.GlobalCatalog | Locations.JoinedDomain | Locations.LocalComputer;
		DirectoryObjectPickerDialog dlg = new()
		{
			TargetComputer = targetComputerName,
			MultiSelect = false,
			SkipDomainControllerCheck = true,
			AllowedLocations = defLoc,
			DefaultLocations = defLoc,
			AllowedObjectTypes = ObjectTypes.Users// | ObjectTypes.WellKnownPrincipals | ObjectTypes.Computers;
		};
		if (NativeMethods.AccountUtils.CurrentUserIsAdmin(targetComputerName)) dlg.AllowedObjectTypes |= ObjectTypes.BuiltInGroups | ObjectTypes.Groups | ObjectTypes.WellKnownPrincipals;
		dlg.DefaultObjectTypes = dlg.AllowedObjectTypes;
		dlg.AttributesToFetch.Add("objectSid");

		DialogResult res = DialogResult.None;
		try { res = dlg.ShowDialog(parent); } catch { }
		if (res == DialogResult.OK)
		{
			if (dlg.SelectedObject != null)
			{
				try
				{
					acctName = !string.IsNullOrEmpty(dlg.SelectedObject.Upn) ? NameTranslator.TranslateUpnToDownLevel(dlg.SelectedObject.Upn) : dlg.SelectedObject.Name;
				}
				catch
				{
					acctName = dlg.SelectedObject.Name;
				}
				sid = AttrToString(dlg.SelectedObject.FetchedAttributes[0]);
				isGroup = dlg.SelectedObject.SchemaClassName.Equals("Group", StringComparison.OrdinalIgnoreCase);
				isService = NativeMethods.AccountUtils.UserIsServiceAccount(acctName);
				return true;
			}
		}
		isGroup = isService = false;
		sid = null;
		return false;
	}

	private static string AttrToString(object attr)
	{
		object multivaluedAttribute = attr;
		if (multivaluedAttribute is not IEnumerable || multivaluedAttribute is byte[] || multivaluedAttribute is string)
			multivaluedAttribute = new[] { multivaluedAttribute };

		List<string> list = [];

		foreach (object attribute in (IEnumerable)multivaluedAttribute)
		{
			switch (attribute)
			{
				case null:
					list.Add(string.Empty);
					break;
				case byte[] bytes:
					list.Add(BytesToString(bytes));
					break;
				default:
					list.Add(attribute.ToString());
					break;
			}
		}

		return string.Join("|", [.. list]);
	}

	private static string BytesToString(byte[] bytes)
	{
		try { return new Guid(bytes).ToString("D"); }
		catch { }

		try { return new SecurityIdentifier(bytes, 0).ToString(); }
		catch { }

		return "0x" + BitConverter.ToString(bytes).Replace('-', ' ');
	}
}
