using System.Globalization;
using System.Text;

namespace graduation_project_backend.Services.Moderation;

/// <summary>
/// Complementary Arabic and English profanity filter.
/// Uses Unicode normalization, diacritic/tatweel stripping, leetspeak normalization,
/// repeat collapsing, and obfuscated single-character sequence merging with
/// whole-token matching to avoid false positives on benign words.
/// </summary>
public static class LocalProfanityFilter
{
    private static readonly HashSet<string> BannedEnglishWords = new(StringComparer.Ordinal)
    {
        "fuck", "fucker", "fucking", "fucked", "motherfucker",
        "shit", "shitty", "bullshit",
        "bitch", "bitches",
        "asshole", "bastard", "cunt", "dickhead", "whore", "slut",
        "nigger", "nigga", "faggot", "retard", "retarded", "kys"
    };

    // Stored in normalized Arabic form (alef variants -> ا, taa marbuta -> ه, alef maqsura -> ي, hamza seats normalized).
    private static readonly HashSet<string> BannedArabicWords = new(StringComparer.Ordinal)
    {
        "كلب", "حمار", "غبي", "احمق", "حقير", "تافه", "زباله", "منحط",
        "قذر", "وسخ", "سافل", "وقح", "لعنه", "يلعن", "ابنالكلب",
        "شرموط", "شرموطه", "قحبه", "عاهر", "عاهره", "منيوك", "متناك",
        "خول", "عرص", "ديوث", "زبي", "كسمك", "كسامك", "ابنالشرموطه",
        "ابنالقحبه", "ابنالوسخه", "اخرس", "انقلع", "ملعون"
    };

    private static readonly string[] BannedPhrases =
    [
        "kill yourself",
        "go die",
        "fuck you",
        "son of a bitch",
        "ابن الكلب",
        "ابن الحرام",
        "ابن الشرموطه",
        "ابن القحبه",
        "ابن الوسخه",
        "كس امك",
        "الله يلعنك",
        "يلعن ابوك",
        "يلعن امك",
        "انقلع من هنا"
    ];

    public static bool ContainsAbusiveContent(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = NormalizeText(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        var tokens = ExtractTokens(normalized);
        if (tokens.Count == 0)
        {
            return false;
        }

        // 1. Check whole-token matches (and repeat-collapsed forms)
        foreach (var token in tokens)
        {
            if (IsBannedToken(token))
            {
                return true;
            }
        }

        // 2. Check normalized phrase matches on whole-word boundaries
        var joinedTokens = string.Join(' ', tokens);
        var collapsedTokens = tokens.Select(CollapseRepeatedCharacters).ToList();
        var joinedCollapsed = string.Join(' ', collapsedTokens);

        foreach (var phrase in BannedPhrases)
        {
            var normalizedPhrase = NormalizeText(phrase);
            if (ContainsWholePhrase(joinedTokens, normalizedPhrase) ||
                ContainsWholePhrase(joinedCollapsed, normalizedPhrase))
            {
                return true;
            }
        }

        // 3. Detect obfuscated single-character runs (e.g. "f u c k", "f.u.c.k", "ك ل ب")
        if (ContainsObfuscatedSingleLetterWord(tokens))
        {
            return true;
        }

        return false;
    }

    public static string NormalizeText(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var decomposed = input.Normalize(NormalizationForm.FormKD);
        var sb = new StringBuilder(decomposed.Length);

        foreach (var ch in decomposed)
        {
            // Strip combining marks (including Arabic tashkeel / diacritics)
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark ||
                category == UnicodeCategory.SpacingCombiningMark ||
                category == UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            // Strip tatweel and zero-width characters
            if (ch == '\u0640' || ch == '\u200B' || ch == '\u200C' || ch == '\u200D' ||
                ch == '\u200E' || ch == '\u200F' || ch == '\uFEFF')
            {
                continue;
            }

            sb.Append(NormalizeCharacter(ch));
        }

        return sb.ToString();
    }

    private static char NormalizeCharacter(char ch) => ch switch
    {
        // Arabic normalization
        'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
        'ة' => 'ه',
        'ى' => 'ي',
        'ؤ' => 'و',
        'ئ' => 'ي',
        'گ' => 'ك',
        'پ' => 'ب',
        'چ' => 'ج',
        'ڤ' => 'ف',
        // Latin lowercase
        >= 'A' and <= 'Z' => char.ToLowerInvariant(ch),
        _ => ch
    };

    private static List<string> ExtractTokens(string normalized)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch) || ch is '@' or '$' or '!')
            {
                current.Append(ch);
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    private static bool IsBannedToken(string token)
    {
        if (token.Length == 0)
        {
            return false;
        }

        // Direct Arabic check
        var arabicClean = StripPunctuationForArabic(token);
        if (arabicClean.Length > 0)
        {
            if (BannedArabicWords.Contains(arabicClean))
            {
                return true;
            }

            var arabicCollapsed = CollapseRepeatedCharacters(arabicClean);
            if (BannedArabicWords.Contains(arabicCollapsed))
            {
                return true;
            }

            // Strip definite article "ال" only when remaining stem is >= 3 chars
            if (arabicCollapsed.StartsWith("ال", StringComparison.Ordinal) && arabicCollapsed.Length >= 5)
            {
                var stem = arabicCollapsed[2..];
                if (BannedArabicWords.Contains(stem))
                {
                    return true;
                }
            }
        }

        // English / leetspeak check
        var latin = NormalizeLeetspeak(token);
        if (latin.Length > 0)
        {
            if (BannedEnglishWords.Contains(latin))
            {
                return true;
            }

            var latinCollapsed = CollapseRepeatedCharacters(latin);
            if (BannedEnglishWords.Contains(latinCollapsed))
            {
                return true;
            }
        }

        return false;
    }

    private static string StripPunctuationForArabic(string token)
    {
        var sb = new StringBuilder(token.Length);
        foreach (var ch in token)
        {
            if (IsArabicLetter(ch))
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }

    private static bool IsArabicLetter(char ch) =>
        (ch >= '\u0621' && ch <= '\u063A') || (ch >= '\u0641' && ch <= '\u064A');

    private static string NormalizeLeetspeak(string token)
    {
        var hasLatin = false;
        var sb = new StringBuilder(token.Length);

        foreach (var ch in token)
        {
            if (ch >= 'a' && ch <= 'z')
            {
                hasLatin = true;
                sb.Append(ch);
            }
            else
            {
                var mapped = ch switch
                {
                    '0' => 'o',
                    '1' or '!' => 'i',
                    '3' => 'e',
                    '4' or '@' => 'a',
                    '5' or '$' => 's',
                    '7' => 't',
                    _ => '\0'
                };
                if (mapped != '\0')
                {
                    sb.Append(mapped);
                }
            }
        }

        // Require at least one real Latin letter so pure numbers like "455" don't match words
        return hasLatin ? sb.ToString() : string.Empty;
    }

    private static string CollapseRepeatedCharacters(string input)
    {
        if (input.Length <= 1)
        {
            return input;
        }

        var sb = new StringBuilder(input.Length);
        char prev = '\0';
        foreach (var ch in input)
        {
            if (ch != prev)
            {
                sb.Append(ch);
                prev = ch;
            }
        }
        return sb.ToString();
    }

    private static bool ContainsWholePhrase(string haystack, string normalizedPhrase)
    {
        if (string.IsNullOrEmpty(normalizedPhrase))
        {
            return false;
        }

        var spacedHaystack = $" {haystack} ";
        var spacedPhrase = $" {normalizedPhrase} ";
        return spacedHaystack.Contains(spacedPhrase, StringComparison.Ordinal);
    }

    private static bool ContainsObfuscatedSingleLetterWord(List<string> tokens)
    {
        var run = new StringBuilder();
        var runCount = 0;

        foreach (var token in tokens)
        {
            var isSingleChar = token.Length == 1 && (char.IsLetter(token[0]) || token[0] is '@' or '$' or '!');
            if (isSingleChar)
            {
                run.Append(token);
                runCount++;
            }
            else
            {
                if (runCount >= 3 && IsBannedToken(run.ToString()))
                {
                    return true;
                }
                run.Clear();
                runCount = 0;
            }
        }

        return runCount >= 3 && IsBannedToken(run.ToString());
    }
}
