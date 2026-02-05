namespace Allen.Common;

public sealed class EnglishVocabularyNormalizer
{
    /* =======================
     *  DATA SETS
     * ======================= */

    private static readonly Dictionary<string, string> IrregularPlurals = new()
    {
        { "children", "child" },
        { "men", "man" },
        { "women", "woman" },
        { "people", "person" },
        { "mice", "mouse" },
        { "geese", "goose" },
        { "feet", "foot" },
        { "teeth", "tooth" },
        { "oxen", "ox" }
    };

    private static readonly HashSet<string> UnchangedNouns =
    new(StringComparer.OrdinalIgnoreCase)
    {
        "sheep", "fish", "deer", "species", "aircraft",
        "news", "means", "series",
        "information", "equipment", "furniture",
        "money", "rice", "advice", "knowledge",
        "luggage", "homework", "traffic",
        "physics", "economics", "mathematics"
    };

    private static readonly Dictionary<string, string> ClassicalPlurals = new()
    {
        { "analyses", "analysis" },
        { "criteria", "criterion" },
        { "phenomena", "phenomenon" }
    };

    private static readonly HashSet<string> AdjectiveEndingWithEd =
    new(StringComparer.OrdinalIgnoreCase)
    {
        "red", "tired", "wicked", "naked", "rugged",
        "crooked", "sacred", "learned", "aged"
    };

    /* =======================
     *  NOUN NORMALIZATION
     * ======================= */

    public static string NormalizeNoun(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        var word = input.Trim().ToLowerInvariant();

        if (word.Length <= 2)
            return word;

        if (UnchangedNouns.Contains(word))
            return word;

        if (IrregularPlurals.TryGetValue(word, out var irregular))
            return irregular;

        if (ClassicalPlurals.TryGetValue(word, out var classical))
            return classical;

        // studies → study
        if (word.EndsWith("ies") && word.Length > 4)
            return word[..^3] + "y";

        // knives → knife, wolves → wolf
        if (word.EndsWith("ves") && word.Length > 4)
        {
            var stem = word[..^3];

            if (stem.EndsWith("li") || stem.EndsWith("wi") || stem.EndsWith("kni"))
                return stem + "fe";

            return stem + "f";
        }

        // boxes, churches, dishes
        if (word.EndsWith("es") &&
            (word.EndsWith("ses") ||
             word.EndsWith("xes") ||
             word.EndsWith("ches") ||
             word.EndsWith("shes") ||
             word.EndsWith("zes")))
        {
            return word[..^2];
        }

        // caves → cave (guard us / is / ss / ics)
        if (word.EndsWith("s") &&
            !word.EndsWith("ss") &&
            !word.EndsWith("us") &&
            !word.EndsWith("is") &&
            !word.EndsWith("ics"))
        {
            return word[..^1];
        }

        return word;
    }

    /* =======================
     *  VERB NORMALIZATION
     * ======================= */

    public static IEnumerable<string> NormalizeVerb(string word)
    {
        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (word.Length <= 3)
            return results;

        // studied → study
        if (word.EndsWith("ied"))
            results.Add(word[..^3] + "y");

        // played → play (but skip adjectives)
        if (word.EndsWith("ed") &&
            word.Length > 4 &&
            !AdjectiveEndingWithEd.Contains(word))
        {
            results.Add(word[..^2]);
        }

        // running → run
        if (word.EndsWith("ing") && word.Length > 5)
        {
            var stem = word[..^3];

            // double consonant: running → run
            if (stem.Length > 1 && stem[^1] == stem[^2])
                stem = stem[..^1];

            results.Add(stem);
        }

        return results;
    }

    /* =======================
     *  SEARCH PIPELINE
     * ======================= */

    public static IEnumerable<string> GenerateSearchVariants(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Enumerable.Empty<string>();

        var raw = input.Trim().ToLowerInvariant();

        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            raw
        };

        // noun normalization
        var noun = NormalizeNoun(raw);
        results.Add(noun);

        // verb normalization (always from RAW)
        foreach (var verb in NormalizeVerb(raw))
            results.Add(verb);

        return results;
    }
}
