using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frontend.Pages
{
    public class ReportsByDomainModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ReportsByDomainModel> _logger;

        public Dictionary<string, Dictionary<string, List<Report>>> ReportsByDomain { get; set; }
        public string[] MonthNames { get; } = new[] { "Janvier", "Février", "Mars", "Avril", "Mai", "Juin", "Juillet", "Août", "Septembre", "Octobre", "Novembre", "Décembre" };
        public string ErrorMessage { get; set; }
        public SelectList Domaines { get; set; }
        public SelectList CodeCategories { get; set; }
        public SelectList Statuts { get; set; }
        public int SelectedYear { get; set; }
        public int? SelectedDomaineId { get; set; }
        public string? SelectedDomaineName { get; set; }
        public int? SelectedCodeCategorieId { get; set; }
        public string? LieuOccurrence { get; set; }
        public int? SelectedStatutId { get; set; }

        public string SortField { get; set; } = "DateEvenement";
        public string SortOrder { get; set; } = "asc";
        public string SearchTerm { get; set; }

        public ReportsByDomainModel(IHttpClientFactory httpClientFactory, ILogger<ReportsByDomainModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            ReportsByDomain = new Dictionary<string, Dictionary<string, List<Report>>>();
        }
        [Authorize(Policy = "AdminLecteur")]
        public async Task OnGetAsync(int? domaineId, int? year, int? codeCategorieId = null, string? lieuOccurrence = null, int? statutId = null, string sort = "DateEvenement", string order = "asc", string search = "")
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
                var domainTask = httpClient.GetAsync("api/Domaine");
                var categoryTask = httpClient.GetAsync("api/CodeCategorie");
                var statutTask = httpClient.GetAsync("api/Statut");

                await Task.WhenAll(domainTask, categoryTask, statutTask);


                domainTask.Result.EnsureSuccessStatusCode();
                var domainJsonContent = await domainTask.Result.Content.ReadAsStringAsync();
                var domainOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var domaines = JsonSerializer.Deserialize<List<IdNameDto>>(domainJsonContent, domainOptions);

                if (domaines != null && domaines.Any())
                {
                    Domaines = new SelectList(domaines.OrderBy(d => d.Nom), "Id", "Nom");
                    SelectedDomaineId = domaineId ?? domaines.OrderBy(d => d.Nom).First().Id;
                    SelectedDomaineName = domaines.FirstOrDefault(d => d.Id == SelectedDomaineId)?.Nom;
                }
                else
                {
                    Domaines = new SelectList(new List<SelectListItem>());
                    ErrorMessage = "Aucun domaine disponible.";
                    return;
                }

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
                _logger.LogError(ex, "Erreur lors de la récupération des domaines/catégories depuis api/Domaine et api/CodeCategorie.");
                ErrorMessage = "Impossible de charger les domaines et catégories.";
                return;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des domaines/catégories.");
                ErrorMessage = "Erreur de traitement des données des domaines/catégories.";
                return;
            }

            SelectedYear = year ?? DateTime.Now.Year;
            SortField = sort;
            SortOrder = order;
            SearchTerm = search ?? "";
            LieuOccurrence = lieuOccurrence;

            if (SelectedDomaineId.HasValue)
            {
                try
                {
                    var queryParams = $"?domaineId={SelectedDomaineId}&year={SelectedYear}";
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

                    var response = await httpClient.GetAsync($"api/Report/ByDomainAndYear{queryParams}");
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
                    if (sort == "Month" && SortOrder == "desc")
                    {
                        orderedMonths.Reverse();
                    }
                    ReportsByDomain = reports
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

                    _logger.LogInformation("Reports loaded for domain {DomaineId} and year {Year}. Total Reports: {Count}", SelectedDomaineId, SelectedYear, reports.Count);
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError(ex, "Erreur lors de la récupération des rapports pour domaine {DomaineId} et année {Year}.", SelectedDomaineId, SelectedYear);
                    ErrorMessage = "Impossible de charger les rapports. Veuillez réessayer.";
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Erreur de désérialisation des rapports.");
                    ErrorMessage = "Erreur de traitement des données des rapports.";
                }
            }
        }

        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> OnPostDeleteAsync(int id, int? domaineId, int? year, int? codeCategorieId = null, string? lieuOccurrence = null,int? statutId = null)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de la suppression.");
                return RedirectToPage("/Login");
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.DeleteAsync($"api/Report/{id}");
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Rapport avec ID {Id} supprimé avec succès.", id);
                    return RedirectToPage(new
                    {
                        domaineId,
                        year,
                        codeCategorieId,
                        lieuOccurrence,
                        sort = "DateEvenement",
                        order = "asc",
                        search = Request.Query["search"]
                    });
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Erreur lors de la suppression du rapport ID {Id}: {StatusCode} - {Error}", id, response.StatusCode, errorContent);
                    ErrorMessage = $"Erreur lors de la suppression du rapport: {response.StatusCode}";
                    await OnGetAsync(domaineId, year, codeCategorieId, lieuOccurrence, statutId, "DateEvenement", "asc", Request.Query["search"]);
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API backend lors de la suppression du rapport ID {Id}.", id);
                ErrorMessage = "Impossible de se connecter au serveur pour supprimer le rapport.";
                await OnGetAsync(domaineId, year, codeCategorieId, lieuOccurrence, statutId, "DateEvenement", "asc", Request.Query["search"]);
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors de la suppression du rapport ID {Id}.", id);
                ErrorMessage = "Une erreur inattendue est survenue lors de la suppression.";
                await OnGetAsync(domaineId, year, codeCategorieId, lieuOccurrence, statutId, "DateEvenement", "asc", Request.Query["search"]);
                return Page();
            }
        }

        [Authorize(Policy = "Admin")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> OnPostImportAsync(IFormFile file)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return new JsonResult(new { success = false, message = "Utilisateur non authentifié" });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de l'import.");
                return new JsonResult(new { success = false, message = "Token d'authentification manquant" });
            }

            if (file == null || file.Length == 0)
            {
                return new JsonResult(new { success = false, message = "Aucun fichier sélectionné" });
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                using var content = new MultipartFormDataContent();
                using var fileContent = new StreamContent(file.OpenReadStream());
                fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
                content.Add(fileContent, "file", file.FileName);

                var response = await httpClient.PostAsync("api/Import/import", content);

                var contentType = response.Content.Headers.ContentType?.MediaType;

                if (contentType?.Contains("spreadsheetml") == true)
                {
                    var errorBytes = await response.Content.ReadAsByteArrayAsync();
                    return File(errorBytes, contentType, "import_errors.xlsx");
                }

                var result = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Réponse API import: {Result}", result);

                try
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var importResult = JsonSerializer.Deserialize<ImportResultDto>(result, options);

                    if (importResult?.Success == true)
                    {
                        _logger.LogInformation("Import réussi pour l'utilisateur ");
                        return new JsonResult(new { success = true, message = "Import réussi" });
                    }
                    else
                    {
                        return new JsonResult(new { success = false, message = importResult?.Message ?? "Erreur lors de l'import" });
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Erreur de désérialisation de la réponse JSON: {Response}", result);
                    return new JsonResult(new { success = false, message = "Réponse invalide du serveur" });
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API lors de l'import");
                return new JsonResult(new { success = false, message = "Impossible de se connecter au serveur" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'import");
                return new JsonResult(new { success = false, message = "Erreur inattendue lors de l'import" });
            }
        }

        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> OnGetExportAsync(int year)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return new JsonResult(new { success = false, message = "Utilisateur non authentifié" });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de l'export.");
                return new JsonResult(new { success = false, message = "Token d'authentification manquant" });
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync($"api/Import/export?year={year}");

                if (response.IsSuccessStatusCode)
                {
                    var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    var fileName = $"export_{year}.xlsx";
                    var bytes = await response.Content.ReadAsByteArrayAsync();

                    _logger.LogInformation("Export réussi pour l'année {Year}", year);
                    return File(bytes, contentType, fileName);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Erreur API lors de l'export: {StatusCode} - {Error}", response.StatusCode, errorContent);
                    return new JsonResult(new { success = false, message = $"Erreur serveur: {response.StatusCode}" });
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API lors de l'export");
                return new JsonResult(new { success = false, message = "Impossible de se connecter au serveur" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'export");
                return new JsonResult(new { success = false, message = "Erreur inattendue lors de l'export" });
            }
        }
    }
}