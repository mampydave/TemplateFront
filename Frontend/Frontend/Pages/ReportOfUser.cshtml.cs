using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;

namespace Frontend.Pages
{
    [Authorize(Policy = "Utilisateur")]
    public class ReportOfUserModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ReportOfUserModel> _logger;

        public Dictionary<string, Dictionary<string, List<Report>>> ReportsOfUser { get; set; }
        public string[] MonthNames { get; } = new[] { "Janvier", "Février", "Mars", "Avril", "Mai", "Juin", "Juillet", "Août", "Septembre", "Octobre", "Novembre", "Décembre" };
        public string ErrorMessage { get; set; }
        public SelectList CodeCategories { get; set; }
        public SelectList Statuts { get; set; }
        public int SelectedYear { get; set; }
        public int? SelectedCodeCategorieId { get; set; }
        public string? LieuOccurrence { get; set; }
        public int? SelectedStatutId { get; set; }
        public string SortField { get; set; } = "DateEvenement";
        public string SortOrder { get; set; } = "asc";
        public string SearchTerm { get; set; }

        public ReportOfUserModel(IHttpClientFactory httpClientFactory, ILogger<ReportOfUserModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            ReportsOfUser = new Dictionary<string, Dictionary<string, List<Report>>>();
        }

        public async Task OnGetAsync(int? year, int? codeCategorieId = null, string? lieuOccurrence = null, int? statutId = null, string sort = "DateEvenement", string order = "asc", string search = "")
        {
            if (!User.Identity.IsAuthenticated)
            {
                Response.Redirect("/Login");
                return;
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié.");
                Response.Redirect("/Login");
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var categoryTask = httpClient.GetAsync("api/CodeCategorie");
                var statutTask = httpClient.GetAsync("api/Statut");

                await Task.WhenAll(categoryTask, statutTask);

                categoryTask.Result.EnsureSuccessStatusCode();
                var categoryJsonContent = await categoryTask.Result.Content.ReadAsStringAsync();
                var categoryOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var categories = JsonSerializer.Deserialize<List<IdNameDto>>(categoryJsonContent, categoryOptions);

                if (categories != null && categories.Any())
                {
                    CodeCategories = new SelectList(categories.OrderBy(c => c.Nom), "Id", "Nom");
                    SelectedCodeCategorieId = codeCategorieId;
                }
                else
                {
                    CodeCategories = new SelectList(new List<SelectListItem>());
                    SelectedCodeCategorieId = null;
                }

                statutTask.Result.EnsureSuccessStatusCode();
                var statutJsonContent = await statutTask.Result.Content.ReadAsStringAsync();
                var statutOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var statuts = JsonSerializer.Deserialize<List<IdNameDto>>(statutJsonContent, statutOptions);
                if (statuts != null && statuts.Any())
                {
                    Statuts = new SelectList(statuts.OrderBy(s => s.Nom), "Id", "Nom");
                    SelectedStatutId = statutId;
                }
                else
                {
                    Statuts = new SelectList(new List<SelectListItem>());
                    SelectedStatutId = null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des catégories depuis api/CodeCategorie.");
                ErrorMessage = "Impossible de charger les catégories.";
                CodeCategories = new SelectList(new List<SelectListItem>());
                SelectedCodeCategorieId = null;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des catégories.");
                ErrorMessage = "Erreur de traitement des données des catégories.";
                CodeCategories = new SelectList(new List<SelectListItem>());
                SelectedCodeCategorieId = null;
            }

            SelectedYear = year ?? DateTime.Now.Year;
            SortField = sort;
            SortOrder = order;
            SearchTerm = search ?? "";
            LieuOccurrence = lieuOccurrence;

            try
            {
                var queryParams = $"?year={SelectedYear}";
                if (SelectedCodeCategorieId.HasValue)
                {
                    queryParams += $"&codeCategorieId={SelectedCodeCategorieId.Value}";
                }
                if (!string.IsNullOrEmpty(LieuOccurrence))
                {
                    queryParams += $"&lieuOccurrence={Uri.EscapeDataString(LieuOccurrence)}";
                }
                if (SelectedStatutId.HasValue)
                {
                    queryParams += $"&statutId={SelectedStatutId.Value}";
                }

                var response = await httpClient.GetAsync($"api/Report/AccededByUser{queryParams}");
                response.EnsureSuccessStatusCode();

                var jsonContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Received JSON from API: {Json}", jsonContent);

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var reportDtos = JsonSerializer.Deserialize<List<ReportMinimalDto>>(jsonContent, options);

                if (reportDtos == null)
                {
                    _logger.LogError("Deserialization returned null for ReportResponseDto.");
                    ErrorMessage = "Erreur de traitement des données des rapports.";
                    return;
                }

                var reports = reportDtos.Select(dto => new Report
                {
                    Id = dto.Id,
                    Reference = dto.Reference ?? "",
                    DateEvenement = dto.DateEvenement,
                    TypeEvenement = dto.TypeEvenement?.Nom ?? "",
                    Description = dto.Description ?? "",
                    IndiceRisque = dto.IndiceRisque?.Nom ?? "",
                    Statut = dto.Statut?.Nom ?? "",
                    CodeCategorie = dto.CodeCategorie?.Nom ?? "",
                    LieuOccurrence = dto.LieuOccurrence ?? "",
                    Domaine = dto.Domaine?.Nom ?? ""
                }).ToList();

                if (!string.IsNullOrEmpty(SearchTerm))
                {
                    reports = reports.Where(r =>
                        r.Reference?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) == true ||
                        r.TypeEvenement?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) == true ||
                        r.Description?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) == true ||
                        r.IndiceRisque?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) == true ||
                        r.Statut?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) == true).ToList();
                }

                if (sort == "Month")
                {
                    reports = SortOrder == "asc"
                        ? reports.OrderBy(r => r.DateEvenement?.Month ?? 0).ToList()
                        : reports.OrderByDescending(r => r.DateEvenement?.Month ?? 0).ToList();
                }
                else
                {
                    reports = SortOrder == "asc"
                        ? reports.OrderBy(r => r.GetType().GetProperty(SortField)?.GetValue(r)).ToList()
                        : reports.OrderByDescending(r => r.GetType().GetProperty(SortField)?.GetValue(r)).ToList();
                }

                var orderedMonths = MonthNames.ToList();
                //if (sort == "Month" && SortOrder == "desc")
                //{
                //    orderedMonths.Reverse();
                //}
                ReportsOfUser = reports
                    .GroupBy(r => r.Domaine)
                    .OrderBy(g => g.Key)
                    .ToDictionary(
                        domainGroup => domainGroup.Key,
                        domainGroup => orderedMonths
                            .ToDictionary(
                                month => month,
                                month => domainGroup
                                    .Where(r => r.DateEvenement?.Month == Array.IndexOf(MonthNames, month) + 1)
                                    .OrderBy(r => r.DateEvenement)
                                    .ToList()
                            )
                    );

                _logger.LogInformation("Reports loaded for user and year {Year}. Total Reports: {Count}", SelectedYear, reports.Count);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des rapports pour l'utilisateur et année {Year}.", SelectedYear);
                ErrorMessage = "Impossible de charger les rapports. Veuillez réessayer.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des rapports.");
                ErrorMessage = "Erreur de traitement des données des rapports.";
            }
        }
    }
}