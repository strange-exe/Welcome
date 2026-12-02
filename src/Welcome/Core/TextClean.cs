using System.Globalization;
using System.Text;

namespace Welcome.Core;

/// <summary>Makes user-typed text safe to show: no control or bidi-override characters, one line, a length limit.</summary>
public static class TextClean
{
    // Zero-width non-joiner and joiner shape Devanagari conjuncts and join emoji sequences, so they stay.
    private const char Zwnj = (char)0x200C, Zwj = (char)0x200D;

    /// <summary>Cleans <paramref name="s"/> and keeps at most <paramref name="maxElements"/> user-perceived characters
    /// (grapheme clusters, so an emoji sequence or a Devanagari syllable counts once and is never cut in half).</summary>
    public static string Clean(string s, int maxElements)
    {
        if (string.IsNullOrEmpty(s) || maxElements <= 0) return "";
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            var cat = char.GetUnicodeCategory(c);
            if (c == Zwnj || c == Zwj) { sb.Append(c); continue; }
            if (cat is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
            {
                if (c is '\t' or '\n' or '\r') sb.Append(' ');
                continue;
            }
            if (cat == UnicodeCategory.SpaceSeparator) { sb.Append(' '); continue; }
            sb.Append(c);
        }
        // Collapse runs of spaces and trim.
        var collapsed = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));

        var info = new StringInfo(collapsed);
        return info.LengthInTextElements <= maxElements ? collapsed : info.SubstringByTextElements(0, maxElements).TrimEnd();
    }

    /// <summary>True when the text has Devanagari letters, so the page can tag it lang="hi" and pick a font that has them.</summary>
    public static bool HasDevanagari(string s) => s != null && s.Any(c => c >= (char)0x0900 && c <= (char)0x097F);
}
