using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Win32.TaskScheduler;

internal static class SystemEventEnumerator
{
	private static readonly string[] ForwardLogs = ["Application", "HardwareEvents", "Setup", "System", "ForwardedEvents"];

	private static PropertyInfo SessionHandlePI;

	public static IList<EventKeyword> GetEventKeyword(string computerName, string provider)
	{
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			using ProviderMetadata meta = new(provider, session, CultureInfo.CurrentUICulture);
			return meta.Keywords;
		}
		catch { }
		return null;
	}

	public static object[] GetEventLogDisplayObjects(string computerName, bool filterForTasks = true)
	{
		List<ListControlItem> ret = [];
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			foreach (string s in session.GetLogNames())
			{
				try
				{
					EventLogConfiguration cfg = new(s, session);
					if (!filterForTasks || IsValidTaskLog(cfg))
						ret.Add(new ListControlItem(session.GetLogDisplayName(s), s));
				}
				catch (Exception e) { Debug.WriteLine($"Couldn't get display name for event log '{s}': {e.Message}"); }
			}
			ret.Sort();
		}
		catch { }
		return [.. ret];
	}

	public static List<EventLogConfiguration> GetEventLogs(string computerName, bool filterForTasks = true)
	{
		List<EventLogConfiguration> ret = [];
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			foreach (string s in session.GetLogNames())
			{
				try
				{
					EventLogConfiguration cfg = new(s, session);
					if (!filterForTasks || IsValidTaskLog(cfg))
						ret.Add(cfg);
				}
				catch (Exception e) { Debug.WriteLine($"Couldn't get config for event log '{s}': {e.Message}"); }
			}
		}
		catch { }
		return ret;
	}

	public static EventLogSession GetEventLogSession(string computerName)
	{
		bool isLocal = string.IsNullOrEmpty(computerName) || computerName == "." || computerName.Equals(Environment.MachineName, StringComparison.CurrentCultureIgnoreCase);
		return isLocal ? new EventLogSession() : new EventLogSession(computerName);
	}

	public static List<string> GetEventLogStrings(string computerName)
	{
		try
		{
			List<string> ret = GetEventLogs(computerName).ConvertAll(l => l.LogName);
			ret.Sort(StringComparer.OrdinalIgnoreCase);
			return ret;
		}
		catch { }
		return [];
	}

	public static List<string> GetEventProviders(string computerName, string log = null, bool getDisplayName = false)
	{
		List<string> ret = [];
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			IEnumerable<string> names;
			if (string.IsNullOrEmpty(log))
			{
				names = session.GetProviderNames();
			}
			else
			{
				using EventLogConfiguration ec = new(log, session);
				names = ec.ProviderNames;
			}
			if (names != null)
			{
				ret.AddRange(names);
				ret.Sort(StringComparer.OrdinalIgnoreCase);
				if (getDisplayName)
				{
					for (int i = 0; i < ret.Count; i++)
					{
						string dn = ret[i];
						try
						{
							ProviderMetadata md = new(ret[i], session, CultureInfo.CurrentUICulture);
							if (!string.IsNullOrEmpty(md.DisplayName)) dn = md.DisplayName;
							string[] spl = dn.Split('-');
							dn = spl[spl.Length - 1];
						}
						catch { }
						ret[i] = string.Concat(ret[i], "|", dn);
					}
				}
			}
		}
		catch { }
		return ret;
	}

	public static List<KeyValuePair<int, string>> GetEventTasks(string computerName, IEnumerable<string> providers)
	{
		Dictionary<int, string> ret = [];
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			foreach (string item in providers)
			{
				ProviderMetadata md = new(item, session, CultureInfo.CurrentUICulture);
				foreach (EventTask t in md.Tasks)
					if (!ret.ContainsKey(t.Value))
						ret.Add(t.Value, t.DisplayName);
			}
		}
		catch { }
		return [with(ret)];
	}

	public static string GetLogDisplayName(this EventLogSession session, string logPath)
	{
		int capacity = 0x200, bufferUsed = 0, error = 0;
		string str = logPath;
		StringBuilder displayName = new(capacity);

		// Get handle
		IntPtr hEvt = IntPtr.Zero;
		if (SessionHandlePI == null)
		{
			Type elhType = session?.GetType().Assembly.GetType("System.Diagnostics.Eventing.Reader.EventLogHandle");
			SessionHandlePI = session?.GetType().GetProperty("Handle", BindingFlags.Instance | BindingFlags.NonPublic, null, elhType, Type.EmptyTypes, null);
		}
		object o = SessionHandlePI?.GetValue(session, null);
		if (o != null)
			hEvt = ((SafeHandle)o).DangerousGetHandle();

		if (!EvtIntGetClassicLogDisplayName(hEvt, logPath, 0, 0, capacity, displayName, ref bufferUsed))
		{
			error = Marshal.GetLastWin32Error();
			if (error == 0x7a)
			{
				displayName = new StringBuilder(bufferUsed);
				capacity = bufferUsed;
				error = 0;
				if (!EvtIntGetClassicLogDisplayName(hEvt, logPath, 0, 0, capacity, displayName, ref bufferUsed))
					throw new Win32Exception();
			}
		}

		if (error == 0 && !string.IsNullOrEmpty(displayName.ToString()))
			str = displayName.ToString();
		return str;
	}

	public static List<string> GetLogsForProviders(string computerName, IEnumerable<string> providers)
	{
		List<string> ret = [];
		try
		{
			using EventLogSession session = GetEventLogSession(computerName);
			foreach (string item in providers)
			{
				ProviderMetadata md = new(item, session, CultureInfo.CurrentUICulture);
				ret.AddRange(new List<EventLogLink>(md.LogLinks).ConvertAll(ll => ll.LogName));
			}
		}
		catch { }
		ret.RemoveDuplicates();
		return ret;
	}

	[DllImport("wevtapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool EvtIntGetClassicLogDisplayName(IntPtr session, [MarshalAs(UnmanagedType.LPWStr)] string logName, int locale, int flags, int bufferSize, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder displayName, ref int bufferUsed);

	private static bool IsDirect(EventLogConfiguration log) => log.LogType is EventLogType.Debug or EventLogType.Analytical;

	private static bool IsValidTaskLog(EventLogConfiguration log)
	{
		if (log == null)
			return false;
		bool canFwd = Array.Exists(ForwardLogs, s => string.Equals(s, log.LogName, StringComparison.OrdinalIgnoreCase));
		return (canFwd || !log.IsClassicLog) && !IsDirect(log);
	}

	private static void RemoveDuplicates<T>(this List<T> list)
	{
		list.Sort();
		int index = 0;
		while (index < list.Count - 1)
		{
			if (Equals(list[index], list[index + 1]))
				list.RemoveAt(index);
			else
				index++;
		}
	}
}