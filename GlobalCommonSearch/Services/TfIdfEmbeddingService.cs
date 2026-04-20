using GlobalCommonSearch.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GlobalCommonSearch.Services
{
    public class TfIdfEmbeddingService : IEmbeddingService
    {
        private readonly Dictionary<string, DocumentVector> _invertedIndex;
        private readonly List<string> _vocabulary;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TfIdfEmbeddingService> _logger;

        public TfIdfEmbeddingService(DbContent context, IMemoryCache cache, ILogger<TfIdfEmbeddingService> logger)
        {
            _cache = cache;
            _logger = logger;
            var indexTask = BuildInvertedIndexAsync(context);
            _invertedIndex = indexTask.GetAwaiter().GetResult();
            _vocabulary = _invertedIndex.Keys.OrderBy(k => k).ToList();
        }

        public async Task<float[]> GetEmbeddingAsync(string text)
        {
            var cacheKey = $"tfidf:{text.GetHashCode()}";
            if (_cache.TryGetValue(cacheKey, out float[]? cached))
                return cached!;

            var terms = Tokenize(text).ToList();
            var vector = new float[_vocabulary.Count];
            var termFreq = new Dictionary<string, int>();

            foreach (var term in terms)
            {
                termFreq[term] = termFreq.GetValueOrDefault(term, 0) + 1;
            }

            for (int i = 0; i < _vocabulary.Count; i++)
            {
                var term = _vocabulary[i];
                if (termFreq.TryGetValue(term, out var tf))
                {
                    if (_invertedIndex.TryGetValue(term, out var docVector))
                    {
                        var df = docVector.Documents.Count;
                        var idf = Math.Log((double)_invertedIndex.Count / (1 + df));
                        vector[i] = (float)(tf * idf);
                    }
                }
            }

            _cache.Set(cacheKey, vector, TimeSpan.FromHours(1));
            return vector;
        }

        public Task<float[]> GetPrecomputedEmbeddingAsync(string id) =>
            Task.FromResult(new float[0]);

        public Task StoreEmbeddingAsync(string id, float[] embedding) => Task.CompletedTask;

        private async Task<Dictionary<string, DocumentVector>> BuildInvertedIndexAsync(DbContent context)
        {
            var items = await context.GlobalSearchIndex.Where(x => x.IsActive).ToListAsync();
            var index = new Dictionary<string, DocumentVector>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                var text = $"{item.ModuleName} {item.FeatureName ?? ""} {item.DisplayText} {item.Keywords ?? ""}";
                var terms = Tokenize(text);

                foreach (var term in terms)
                {
                    if (!index.TryGetValue(term, out var docVector))
                    {
                        docVector = new DocumentVector { Term = term };
                        index[term] = docVector;
                    }
                    if (!docVector.Documents.Contains(item.Id))
                        docVector.Documents.Add(item.Id);
                }
            }

            _logger.LogInformation("Built TF-IDF index with {TermCount} terms across {DocCount} documents",
                index.Count, items.Count);
            return index;
        }

        public static IEnumerable<string> Tokenize(string text)
        {
            return text.ToLower()
                .Split(new[] { ' ', '.', ',', '!', '?', '-' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 2 && !StopWords.Contains(t))
                .Distinct();
        }

        private static readonly HashSet<string> StopWords = new()
        {
            "the", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by", "can", "i", "a", "an"
        };
    }

    public interface IEmbeddingService
    {
        Task<float[]> GetEmbeddingAsync(string text);
        Task<float[]> GetPrecomputedEmbeddingAsync(string id);
        Task StoreEmbeddingAsync(string id, float[] embedding);
    }

    public class DocumentVector
    {
        public string Term { get; set; } = string.Empty;
        public List<int> Documents { get; set; } = new();
    }
}
