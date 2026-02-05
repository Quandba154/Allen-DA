namespace Allen.API;

public class AddMultipleVocabularyModelValidator: AbstractValidator<AddMultipleVocabularyModel>
{
    public AddMultipleVocabularyModelValidator()
    {
        RuleFor(x => x.Words)
            .NotNull()
                .WithMessage(ErrorMessageBase.Required)
            .NotEmpty()
                .WithMessage(ErrorMessageBase.Required)
            .Must(words => words.Count <= 15)
                .WithMessage(ErrorMessageBase.ListMaxItems)
            .Must(NoDuplicateWords)
                .WithMessage("Words must not contain duplicate values.");

        RuleForEach(x => x.Words)
            .NotNull()
                .WithMessage(ErrorMessageBase.Required)
            .SetValidator(new CreateVocabularyModelValidator());
    }

    // 🔒 Normalize + check duplicate
    private static bool NoDuplicateWords(List<CreateVocabularyModel> words)
    {
        return words
            .Where(w => !string.IsNullOrWhiteSpace(w.Word))
            .Select(w => w.Word.Trim().ToLowerInvariant())
            .Distinct()
            .Count() == words.Count(w => !string.IsNullOrWhiteSpace(w.Word));
    }
}

