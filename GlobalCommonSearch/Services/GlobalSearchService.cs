using GlobalCommonSearch.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;

namespace GlobalCommonSearch.Services
{
    public interface IGlobalSearchService
    {
        Task<List<SearchResult>> SearchAsync(GlobalSearchRequest request);
    }

    public class AdvancedFreeSearchService : IGlobalSearchService
    {
        private readonly DbContent _context;
        private readonly EnhancedSearchNlpProcessor _nlpProcessor;
        private readonly TfIdfEmbeddingService _embeddingService;
        private readonly ILogger<AdvancedFreeSearchService> _logger;
        private readonly IMemoryCache _cache;

        public AdvancedFreeSearchService(
            DbContent context,
            EnhancedSearchNlpProcessor nlpProcessor,
            TfIdfEmbeddingService embeddingService,
            ILogger<AdvancedFreeSearchService> logger,
            IMemoryCache cache)
        {
            _context = context;
            _nlpProcessor = nlpProcessor;
            _embeddingService = embeddingService;
            _logger = logger;
            _cache = cache;
        }

        public async Task<List<SearchResult>> SearchAsync(GlobalSearchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
                return new List<SearchResult>();

            var stopwatch = Stopwatch.StartNew();
            var cacheKey = $"search:{request.Query.GetHashCode()}_{request.MaxResults}";

            if (_cache.TryGetValue(cacheKey, out List<SearchResult>? cached))
            {
                _logger.LogInformation("Cache hit for query: {Query}", request.Query);
                return cached!;
            }

            try
            {
                var processed = _nlpProcessor.Process(request.Query);
                await GenerateEmbedding(processed);

                var candidates = await GetBM25Candidates(processed, request.MaxResults * 5);
                var scoredResults = ScoreAndRank(candidates, processed, request);

                var results = scoredResults.Take(request.MaxResults).ToList();
                _cache.Set(cacheKey, results, TimeSpan.FromMinutes(5));

                _logger.LogInformation("Search completed: {Query} | {Count} results | {Elapsed}ms",
                    request.Query, results.Count, stopwatch.ElapsedMilliseconds);

                return results;
            }
            finally
            {
                stopwatch.Stop();
            }
        }

        private async Task GenerateEmbedding(ProcessedSearchQuery processed)
        {
            processed.QueryEmbedding = await _embeddingService.GetEmbeddingAsync(processed.OriginalQuery);
        }

        private async Task<List<SearchResult>> GetBM25Candidates(ProcessedSearchQuery processed, int maxResults)
        {
            var queryTerms = processed.Keywords.Distinct().ToList();
            var results = new List<SearchResult>();
            var allDocs = await _context.GlobalSearchIndex
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.Priority)
                .Take(200)
                .ToListAsync();

            if (!allDocs.Any()) return results;

            var totalDocs = allDocs.Count;
            var avgDocLength = allDocs.Average(GetDocLength);

            Parallel.ForEach(allDocs, doc =>
            {
                var docScore = CalculateBM25(doc, queryTerms, totalDocs, avgDocLength);
                if (docScore > 0.1) // Threshold
                {
                    lock (results)
                    {
                        results.Add(new SearchResult
                        {
                            Title = doc.DisplayText,
                            Description = doc.Description ?? "",
                            Url = doc.RouteUrl ?? "",
                            ModuleName = doc.ModuleName,
                            EntityType = doc.EntityType,
                            EntityId = doc.EntityId,
                            Icon = GetIcon(doc.EntityType),
                            IsExactMatch = doc.EntityId == processed.DetectedEntityId,
                            KeywordScore = (int)(docScore * 100)
                        });
                    }
                }
            });

            return results.OrderByDescending(x => x.KeywordScore).Take(maxResults).ToList();
        }

        private double CalculateBM25(GlobalSearchIndex doc, List<string> queryTerms, int totalDocs, double avgDocLength)
        {
            const double k1 = 1.2;
            const double b = 0.75;

            double score = 0;
            var docLength = GetDocLength(doc);
            var docTerms = TfIdfEmbeddingService.Tokenize($"{doc.ModuleName} {doc.DisplayText} {doc.Keywords ?? ""}").ToList();

            foreach (var term in queryTerms)
            {
                var tf = docTerms.Count(t => t == term.ToLower());
                if (tf == 0) continue;

                var df = 1; // Simplified document frequency
                var idf = Math.Log((totalDocs - df + 0.5) / (df + 0.5) + 1);
                var termFreq = tf * (k1 + 1) / (tf + k1 * (1 - b + b * (docLength / avgDocLength)));
                score += idf * termFreq;
            }

            return score;
        }

        private List<SearchResult> ScoreAndRank(List<SearchResult> candidates, ProcessedSearchQuery processed, GlobalSearchRequest request)
        {
            if (processed.QueryEmbedding == null) return candidates;

            Parallel.ForEach(candidates, result =>
            {
                result.FuzzyScore = request.EnableFuzzy ? CalculateFuzzyScore(result, processed) : 0;
                result.SemanticScore = CalculateVectorSimilarity(result, processed.QueryEmbedding);
                result.MatchedTerms = FindMatchedTerms(result, processed.Keywords);

                result.FinalScore = (int)(
                    result.KeywordScore * (1 - request.SemanticWeight) +
                    (int)(result.SemanticScore * 100) * request.SemanticWeight +
                    result.FuzzyScore * 0.1 +
                    (result.IsExactMatch ? 300 : 0)
                );
            });

            return candidates.OrderByDescending(x => x.FinalScore).ToList();
        }

        private int CalculateFuzzyScore(SearchResult result, ProcessedSearchQuery processed)
        {
            int score = 0;
            var text = result.Title.ToLower();
            foreach (var term in processed.Keywords.Take(3))
            {
                var similarity = LevenshteinSimilarity(text, term);
                score += (int)(similarity * 100);
            }
            return Math.Max(score / 3, 0);
        }

        private double LevenshteinSimilarity(string s1, string s2)
        {
            var distance = LevenshteinDistance(s1, s2);
            var maxLen = Math.Max(s1.Length, s2.Length);
            return maxLen == 0 ? 1.0 : 1.0 - ((double)distance / maxLen);
        }

        private int LevenshteinDistance(string s, string t)
        {
            int n = s.Length, m = t.Length;
            var d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; d[i, 0] = i++) { }
            for (int j = 0; j <= m; d[0, j] = j++) { }

            for (int i = 1; i <= n; i++)
                for (int j = 1; j <= m; j++)
                {
                    int cost = t[j - 1] == s[i - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            return d[n, m];
        }

        private double CalculateVectorSimilarity(SearchResult result, float[] queryVector)
        {
            var docVector = _embeddingService.GetEmbeddingAsync(result.Title + " " + result.Description).GetAwaiter().GetResult();
            return CosineSimilarity(queryVector, docVector);
        }

        private static double CosineSimilarity(float[] vec1, float[] vec2)
        {
            double dot = 0, norm1 = 0, norm2 = 0;
            var len = Math.Min(vec1.Length, vec2.Length);

            for (int i = 0; i < len; i++)
            {
                dot += vec1[i] * vec2[i];
                norm1 += vec1[i] * vec1[i];
                norm2 += vec2[i] * vec2[i];
            }
            return norm1 == 0 || norm2 == 0 ? 0 : dot / (Math.Sqrt(norm1) * Math.Sqrt(norm2));
        }

        private static List<string> FindMatchedTerms(SearchResult result, List<string> terms)
        {
            var text = (result.Title + " " + result.Description).ToLower();
            return terms.Where(t => text.Contains(t)).ToList();
        }

        private static string GetIcon(string entityType) => entityType.ToLower() switch
        {
            "record" => "📄",
            "navigation" => "📂",
            "feature" => "⚙️",
            _ => "🔍"
        };

        private static int GetDocLength(GlobalSearchIndex doc) =>
            (doc.ModuleName?.Length ?? 0) + (doc.DisplayText?.Length ?? 0) + (doc.Keywords?.Length ?? 0);
    }
}
