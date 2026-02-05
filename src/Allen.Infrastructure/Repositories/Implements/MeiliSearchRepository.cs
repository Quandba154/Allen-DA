using Meilisearch;
using System.Collections.Generic;
using static Meilisearch.TypoTolerance;

namespace Allen.Infrastructure;

[RegisterService(typeof(IMeiliSearchRepository<>))]
public class MeiliSearchRepository<T> : IMeiliSearchRepository<T>
{
    private readonly MeilisearchClient _client;
    private readonly string _indexName;

    public MeiliSearchRepository(MeilisearchClient client)
    {
        _client = client;
        _indexName = "vocabularies";
    }

    private async Task<Meilisearch.Index> GetOrCreateIndexAsync()
    {
        try
        {
            return await _client.GetIndexAsync(_indexName);
        }
        catch (MeilisearchApiError)
        {
            Meilisearch.Index newIndex = _client.Index(_indexName);

            var settings = new Settings
            {
                TypoTolerance = new TypoTolerance
                {
                    Enabled = true,
                    MinWordSizeForTypos = new TypoSize
                    {
                        OneTypo = 4,  
                        TwoTypos = 8  
                    },
                    DisableOnAttributes = new[] { "id" }
                },
                SearchableAttributes = new[] { "word" },
                DisplayedAttributes = new[] { "id", "word" },
                RankingRules = new[]
                {
                    "words",
                    "typo",
                    "proximity",
                    "attribute",
                    "sort",
                    "exactness"
                }
            };

            await newIndex.UpdateSettingsAsync(settings);
            return newIndex;
        }
    }

    public async Task IndexAsync(T entity)
    {
        var index = await GetOrCreateIndexAsync();
        await index.AddDocumentsAsync(new[] { entity });
    }

    public async Task DeleteAsync(Guid id)
    {
        var index = await GetOrCreateIndexAsync();
        await index.DeleteOneDocumentAsync(id.ToString());
    }

    public async Task<IEnumerable<VocabularyMLSModel>> SearchAsync(string word, int limit = 5)
    {
        var index = await GetOrCreateIndexAsync();
        var result = await index.SearchAsync<VocabularyMLSModel>(
                    word,
                    new SearchQuery()
                    {
                        Limit = limit,
                        MatchingStrategy = "last",
                        AttributesToRetrieve = new[] { "id", "word" },
                    }
                );
        return result.Hits;
    }

    public async Task<TaskResource> AddVocabularyAsync(VocabularyMLSModel vocabularyMLSModel)
    {
        var index = await GetOrCreateIndexAsync();

        var task = await index.AddDocumentsAsync(new[] { vocabularyMLSModel });

        await _client.WaitForTaskAsync(task.TaskUid);

        var taskInfo = await _client.GetTaskAsync(task.TaskUid);

        if (taskInfo.Status == TaskInfoStatus.Failed)
        {
            throw new InternalServerException(ErrorMessageBase.CreateFailure, vocabularyMLSModel!.Word!);
        }

        return taskInfo;
    }

    public Meilisearch.MeilisearchClient GetCurrentClientAsync()
    {
        return this._client;
    }

    public async Task<TaskResource> UpdateVocabularyAsync(VocabularyMLSModel vocabularyMLSModel)
    {
        var index = await GetOrCreateIndexAsync();

        var task = await index.UpdateDocumentsAsync(new[] { vocabularyMLSModel });

        await _client.WaitForTaskAsync(task.TaskUid);

        var taskInfo = await _client.GetTaskAsync(task.TaskUid);

        if (taskInfo.Status == TaskInfoStatus.Failed)
        {
            throw new InternalServerException(ErrorMessageBase.CreateFailure, vocabularyMLSModel!.Word!);
        }

        return taskInfo;
    }
    public async Task AddBatchAsync(IEnumerable<T> documents)
    {
        if (documents == null)
            return;

        var docs = documents.ToList();

        if (!docs.Any())
            return;

        var index = await GetOrCreateIndexAsync();

        // 1️⃣ Add batch
        var task = await index.AddDocumentsAsync(docs);

        // 2️⃣ Wait for Meili task
        await _client.WaitForTaskAsync(task.TaskUid);

        // 3️⃣ Check task status
        var taskInfo = await _client.GetTaskAsync(task.TaskUid);

        if (taskInfo.Status == TaskInfoStatus.Failed)
        {
            throw new InternalServerException(ErrorMessageBase.CreateFailure, "MeiliSearch batch indexing failed");
        }
    }
    public async Task ClearIndexAsync()
    {
        try
        {
            await _client.DeleteIndexAsync(_indexName);
        }
        catch (MeilisearchApiError)
        {
        }
    }
}
