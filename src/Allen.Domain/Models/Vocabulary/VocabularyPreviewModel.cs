namespace Allen.Domain;

public class VocabularyPreviewModel
{
    public VocabularyPreviewModel()
    {
        IsExisting = true;
    }

    public VocabularyPreviewModel(bool isExisting)
    {
        IsExisting = isExisting;
    }
    public string Word { get; set; } = null!;
    public VocabularyTopicModel? Topic { get; set; }
    public string Level { get; set; } = null!;
    public bool IsExisting { get; private set; }
    public List<VocabularyMeaningModel> Meanings { get; set; } = [];
}

