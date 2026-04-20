using GlobalCommonSearch.Models;
using GlobalCommonSearch.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace GlobalCommonSearch.Controllers
{

    public class SearchController : Controller
    {
        private readonly IGlobalSearchService _searchService;
        private readonly ILogger<SearchController> _logger;

        public SearchController(IGlobalSearchService searchService, ILogger<SearchController> logger)
        {
            _searchService = searchService;
            _logger = logger;
        }

        // GET: /Search/Index
        public IActionResult Index()
        {
            ViewBag.Title = "Global Search";
            return View(new GlobalSearchRequest());
        }


        [HttpPost]
        public async Task<IActionResult> Results(GlobalSearchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return View("Index", request);
            }

            var results = await _searchService.SearchAsync(request);
            var response = new SearchResponse
            {
                Results = results,
                Stats = new SearchStats
                {
                    TotalResults = results.Count,
                    SearchTimeMs = 0, // Set by service
                    ProcessedTerms = results.FirstOrDefault()?.MatchedTerms ?? new(),
                    Mode = request.Mode.ToString()
                }
            };

            ViewBag.SearchRequest = request;
            return View("_ResultsPartial",response);
        }
    }
}
