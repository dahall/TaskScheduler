using JetBrains.Annotations;
using System.Text.RegularExpressions;

namespace Microsoft.Win32.TaskScheduler;

/// <summary>
/// Represents a wildcard running on the
/// <see cref="System.Text.RegularExpressions"/> engine.
/// </summary>
/// <remarks>
/// Initializes a wildcard with the given search pattern and options.
/// </remarks>
/// <param name="pattern">The wildcard pattern to match.</param>
/// <param name="options">A combination of one or more <see cref="RegexOptions"/>.</param>
public class Wildcard([NotNull] string pattern, RegexOptions options = RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace) : Regex(WildcardToRegex(pattern), options)
{

	/// <summary>
	/// Converts a wildcard to a regular expression.
	/// </summary>
	/// <param name="pattern">The wildcard pattern to convert.</param>
	/// <returns>A regular expression equivalent of the given wildcard.</returns>
	public static string WildcardToRegex([NotNull] string pattern)
	{
		string s = Escape(pattern);
		s = Replace(s, @"(?<!\\)\\\*", @".*"); // Negative Lookbehind
		s = Replace(s, @"\\\\\\\*", @"\*");
		s = Replace(s, @"(?<!\\)\\\?", @".");  // Negative Lookbehind
		s = Replace(s, @"\\\\\\\?", @"\?");
		return string.Concat("^", Replace(s, @"\\\\\\\\", @"\\"), "$");
	}
}
