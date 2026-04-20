using GlobalCommonSearch.Models;
using System.Text.RegularExpressions;

namespace GlobalCommonSearch.Services
{
    public class EnhancedSearchNlpProcessor
    {
        private readonly List<string> _intentWords = new()
        {
            "open", "show", "go", "find", "search", "view", "create", "add", "edit", "display", "delete", "list"
        };

        private readonly List<string> _modules = new()
        {
            "invoice", "user", "vendor", "employee", "customer", "settings", "document", "lims", "label"
        };

        private static readonly Dictionary<string, List<string>> _synonyms = new()
        {
            { "employee", new() { "user", "staff", "worker", "personnel" } },
            { "invoice", new() { "bill", "payment", "receipt", "statement" } },
            { "vendor", new() { "supplier", "partner", "provider" } },
            { "customer", new() { "client", "buyer", "account" } }
        };

        public ProcessedSearchQuery Process(string query)
        {
            var processed = new ProcessedSearchQuery
            {
                OriginalQuery = query,
                NormalizedQuery = NormalizeQuery(query)
            };

            DetectIntentAndAction(processed);
            DetectEntityId(processed);
            DetectModule(processed);
            ExtractAndExpandKeywords(processed);

            return processed;
        }

        private string NormalizeQuery(string query) =>
            Regex.Replace(query.ToLower().Trim(), @"[^\w\s-]", " ")
                 .Replace("?", "").Replace("!", "").Replace(".", "").Replace(",", "");

        private void DetectIntentAndAction(ProcessedSearchQuery processed)
        {
            var words = processed.NormalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                if (_intentWords.Contains(word))
                {
                    processed.Intent = word;
                    break;
                }
            }
        }

        private void DetectEntityId(ProcessedSearchQuery processed)
        {
            var patterns = new[] { @"\b([A-Z]{2,5}-\d{3,})\b", @"\b\d{3,}\b", @"\b[A-Z]{2,5}-\d{1,}\b" };
            foreach (var pattern in patterns)
            {
                var match = Regex.Match(processed.OriginalQuery, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    processed.DetectedEntityId = match.Value;
                    processed.Keywords.Add(match.Value.ToLower());
                    break;
                }
            }
        }

        private void DetectModule(ProcessedSearchQuery processed)
        {
            var words = processed.NormalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                if (_modules.Contains(word))
                {
                    processed.DetectedModule = word;
                    processed.Keywords.Add(word);
                    break;
                }
            }
        }

        private void ExtractAndExpandKeywords(ProcessedSearchQuery processed)
        {
            var words = processed.NormalizedQuery
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(x => x.Length > 2 && !StopWords.Contains(x))
                .Distinct()
                .ToList();

            foreach (var word in words)
            {
                processed.Keywords.Add(word);
                processed.TermFrequencies[word] = words.Count(w => w == word);

                if (_synonyms.TryGetValue(word, out var synonyms))
                {
                    foreach (var synonym in synonyms)
                        processed.ExpandedKeywords.Add(synonym);
                }
            }
        }

        private static readonly HashSet<string> StopWords = new()
        {
            "the", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by", "can", "i", "a", "an"
        };
    }
}
