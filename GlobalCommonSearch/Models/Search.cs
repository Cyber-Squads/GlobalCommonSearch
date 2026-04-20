using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GlobalCommonSearch.Models
{
    public class GlobalSearchRequest
    {
        public string Query { get; set; } = string.Empty;
        public int MaxResults { get; set; } = 20;
        public SearchMode Mode { get; set; } = SearchMode.Hybrid;
        public double SemanticWeight { get; set; } = 0.6;
        public bool EnableFuzzy { get; set; } = true;
        public int FuzzyThreshold { get; set; } = 70;
    }

    public enum SearchMode
    {
        Keyword, Semantic, Hybrid
    }

    public class ProcessedSearchQuery
    {
        public string OriginalQuery { get; set; } = string.Empty;
        public string NormalizedQuery { get; set; } = string.Empty;
        public List<string> Keywords { get; set; } = new();
        public List<string> ExpandedKeywords { get; set; } = new();
        public float[]? QueryEmbedding { get; set; }
        public string? DetectedEntityId { get; set; }
        public string? DetectedModule { get; set; }
        public string? Intent { get; set; }
        public Dictionary<string, int> TermFrequencies { get; set; } = new();
    }

    public class SearchResult
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public int KeywordScore { get; set; }
        public double SemanticScore { get; set; }
        public int FuzzyScore { get; set; }
        public int FinalScore { get; set; }
        public string Icon { get; set; } = string.Empty;
        public bool IsExactMatch { get; set; }
        public List<string> MatchedTerms { get; set; } = new();
    }

    public class SearchResponse
    {
        public List<SearchResult> Results { get; set; } = new();
        public SearchStats Stats { get; set; } = new();
    }

    public class SearchStats
    {
        public int TotalResults { get; set; }
        public double SearchTimeMs { get; set; }
        public List<string> ProcessedTerms { get; set; } = new();
        public string Mode { get; set; } = string.Empty;
    }

    [Table("GlobalSearchIndex")]
    public class GlobalSearchIndex
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(200)]
        public string ModuleName { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? FeatureName { get; set; }

        [MaxLength(500)]
        public string DisplayText { get; set; } = string.Empty;

        public string? Keywords { get; set; }

        [MaxLength(500)]
        public string? RouteUrl { get; set; }

        [MaxLength(100)]
        public string EntityType { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? EntityId { get; set; }

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public int Priority { get; set; } = 0;

        public DateTime LastIndexed { get; set; } = DateTime.UtcNow;
    }
}
