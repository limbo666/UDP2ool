using System.Text.RegularExpressions;
using UDP2ool.Models;

namespace UDP2ool.Services;

public static class RuleMatcher
{
    public static MatchRule? FindFirstMatch(IEnumerable<MatchRule> rules, byte[] rawBytes, string displayText)
    {
        var hex = PayloadCodec.ToHex(rawBytes);

        foreach (var rule in rules)
        {
            if (!rule.Enabled || string.IsNullOrEmpty(rule.Pattern))
                continue;

            if (IsMatch(rule, displayText, hex))
                return rule;
        }
        return null;
    }

    private static bool IsMatch(MatchRule rule, string text, string hex)
    {
        var cmp = rule.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        return rule.MatchMode switch
        {
            RuleMatchMode.Contains => text.Contains(rule.Pattern, cmp),
            RuleMatchMode.StartsWith => text.StartsWith(rule.Pattern, cmp),
            RuleMatchMode.EndsWith => text.EndsWith(rule.Pattern, cmp),
            RuleMatchMode.Exact => string.Equals(text, rule.Pattern, cmp),
            RuleMatchMode.HexContains => NormalizeHex(hex).Contains(NormalizeHex(rule.Pattern), StringComparison.OrdinalIgnoreCase),
            RuleMatchMode.Regex => SafeRegexMatch(rule.Pattern, text, rule.CaseSensitive),
            _ => false
        };
    }

    private static string NormalizeHex(string input)
        => input.Replace(" ", "").Replace("-", "").Replace(":", "").Replace(",", "");

    private static bool SafeRegexMatch(string pattern, string text, bool caseSensitive)
    {
        try
        {
            var opts = RegexOptions.CultureInvariant | (caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase);
            return Regex.IsMatch(text, pattern, opts, TimeSpan.FromMilliseconds(150));
        }
        catch
        {
            return false;
        }
    }
}
