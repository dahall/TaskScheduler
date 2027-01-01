using System;
using System.Collections.Generic;
using System.Globalization;

namespace Microsoft.Win32.TaskScheduler;

/// <summary>
/// Functions to provide localized strings for enumerated types and values.
/// </summary>
public static class TaskEnumGlobalizer
{
	/// <summary>
	/// Gets a string representing the localized value of the provided enum.
	/// </summary>
	/// <param name="enumValue">The enum value.</param>
	/// <returns>A localized string, if available.</returns>
	public static string GetString(object enumValue) => enumValue.GetType().Name switch
	{
		"DaysOfTheWeek" => GetCultureEquivalentString((DaysOfTheWeek)enumValue),
		"MonthsOfTheYear" => GetCultureEquivalentString((MonthsOfTheYear)enumValue),
		"TaskTriggerType" => BuildEnumString("TriggerType", enumValue),
		"WhichWeek" => BuildEnumString("WW", enumValue),
		"TaskActionType" => BuildEnumString("ActionType", enumValue),
		"TaskState" => BuildEnumString("TaskState", enumValue),
		_ => enumValue.ToString(),
	};

	private static string GetCultureEquivalentString(DaysOfTheWeek val)
	{
		if (val == DaysOfTheWeek.AllDays)
			return Properties.Resources.DOWAllDays;

		List<string> s = [with(7)];
		Array vals = Enum.GetValues(val.GetType());
		for (int i = 0; i < vals.Length - 1; i++)
		{
			if ((val & (DaysOfTheWeek)vals.GetValue(i)) > 0)
				s.Add(DateTimeFormatInfo.CurrentInfo.GetDayName((DayOfWeek)i));
		}

		return string.Join(Properties.Resources.ListSeparator, [.. s]);
	}

	private static string GetCultureEquivalentString(MonthsOfTheYear val)
	{
		if (val == MonthsOfTheYear.AllMonths)
			return Properties.Resources.MOYAllMonths;

		List<string> s = [with(12)];
		Array vals = Enum.GetValues(val.GetType());
		for (int i = 0; i < vals.Length - 1; i++)
		{
			if ((val & (MonthsOfTheYear)vals.GetValue(i)) > 0)
				s.Add(DateTimeFormatInfo.CurrentInfo.GetMonthName(i + 1));
		}

		return string.Join(Properties.Resources.ListSeparator, [.. s]);
	}

	private static string BuildEnumString(string preface, object enumValue)
	{
		string[] vals = enumValue.ToString().Split([", "], StringSplitOptions.None);
		if (vals.Length == 0)
			return string.Empty;
		for (int i = 0; i < vals.Length; i++)
			vals[i] = Properties.Resources.ResourceManager.GetString(preface + vals[i]);
		return string.Join(Properties.Resources.ListSeparator, vals);
	}
}
