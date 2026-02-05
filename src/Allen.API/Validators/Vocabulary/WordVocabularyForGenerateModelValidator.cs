namespace Allen.API;

public class WordVocabularyForGenerateModelValidator : AbstractValidator<WordVocabularyForGenerateModel>
{
    public WordVocabularyForGenerateModelValidator()
    {
        RuleFor(x => x.Words)
            .NotNull()
            .NotEmpty()
            .WithMessage(ErrorMessageBase.Required)
            .Must(words => words.Count <= 15)
            .WithMessage(ErrorMessageBase.ListMaxItems)
            .Must(NoDuplicateWords)
                .WithMessage("Words must not contain duplicate values.");

        RuleForEach(x => x.Words)
            .NotEmpty()
            .WithMessage("Word cannot be empty or whitespace")
            .Must(w => !string.IsNullOrWhiteSpace(w))
                .WithMessage("Word cannot be empty or whitespace");
    }

    private static bool NoDuplicateWords(List<string> words)
    {
        return words
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .Select(w => w.Trim().ToLowerInvariant())
            .Distinct()
            .Count() == words.Count(w => !string.IsNullOrWhiteSpace(w));
    }
}
