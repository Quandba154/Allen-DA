namespace Allen.Application;
public interface IVocabularyService
{
    Task<QueryResult<VocabulariesModel>> GetVocabulariesAsync(QueryInfo queryInfo);
    Task<VocabularyModel> GetVocabularyByIdAsync(Guid vocabId);
    Task<QueryResult<VocabularyModel>> GetVocabulariesByTopicIdAsync(Guid topic, QueryInfo queryInfo);
    Task<VocabularyModel> GetVocabularyByWordAsync(string word);
    Task<OperationResult> CreateMultiAsync(AddMultipleVocabularyModel vocabularyModels);
    Task<OperationResult> DeleteAsync(Guid vocabId);
    Task<OperationResult> UpdateAsync(UpdateVocabularyModel updateVocabularyModel, Guid vocabId);
    ///======================== Basic Functions ========================///
    Task<List<VocabularyEntity>> GetVocabulariesByIdsAsync(List<Guid> vocabIds);
    ///======================== Advanced Functions ========================///
    Task<QuizVocabulariesResponeModel> GetQuizVocabulariesAsync(QuizVocabulariesRequestModel model);
    Task<VocabularyGenerateResponseModel> BuildVocabularyByWordsAsync(WordVocabularyForGenerateModel request);
    Task<byte[]> TextToSpeechAsync(string text, string lang = "en-US");
    Task RebuildVocabularyMeiliIndexAsync(int batchSize = 500, CancellationToken cancellationToken = default);
}
