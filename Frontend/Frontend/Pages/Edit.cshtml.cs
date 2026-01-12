using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SDCPS.Dto;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frontend.Pages
{
    [Authorize(Policy = "Admin")]
    public class EditModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<EditModel> _logger;
        private static readonly Dictionary<string, List<string>> Transitions = new()
        {
            { "OPEN", new List<string> { "OPEN","PENDING", "CLOSED" } },
            { "PENDING", new List<string> { "PENDING","CLOSED" } },
            { "CLOSED", new List<string> { "CLOSED","REOPEN" } },
            { "REOPEN", new List<string> { "REOPEN","PENDING", "CLOSED" } }
        };

        [BindProperty]
        public ReportUpdateDto Report { get; set; } = new ReportUpdateDto();
        public string ErrorMessage { get; set; }
        public SelectList? Domaines { get; set; }
        public SelectList? TypesEvenements { get; set; }
        public SelectList? CodesCategories { get; set; }
        public SelectList? Redacteurs { get; set; }
        public SelectList? OperateursConcernes { get; set; }
        public SelectList? PersonnesPrincipales { get; set; }
        public SelectList? PhasesVol { get; set; }
        public SelectList? IndicesRisque { get; set; }
        public SelectList? Statuts { get; set; }
        public SelectList? TypesRapports { get; set; }
        public List<IdNameDto>? RawMaterielCategories { get; set; } = new List<IdNameDto>();
        public SelectList? AutresOperateurs { get; set; }
        public SelectList? AutresPersonnes { get; set; }
        public SelectList? AccesUtilisateurs { get; set; }
        public string UsersByDomaineApiUrl { get; set; } = string.Empty;
        public List<IdNameDto> TableauStatuts { get; set; } = new();


        public QuestionMappings QuestionMappings { get; set; } = new QuestionMappings();

        public EditModel(IHttpClientFactory httpClientFactory, ILogger<EditModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            _logger.LogInformation("OnGetAsync appelé pour id: {Id}", id);

            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de l'édition.");
                return RedirectToPage("/Login");
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            await LoadAllMetadataAsync(httpClient);

            try
            {
                var response = await httpClient.GetAsync($"api/Report/{id}");
                response.EnsureSuccessStatusCode();

                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var reportResponse = JsonSerializer.Deserialize<ReportResponseDto>(jsonContent, options);

                if (reportResponse == null)
                {
                    ErrorMessage = "Rapport non trouvé.";
                    return Page();
                }

                Report.Id = reportResponse.Id;
                Report.UtilisateurId = reportResponse.UtilisateurId;
                Report.DomaineId = reportResponse.DomaineId;
                Report.RefNotification = reportResponse.RefNotification;
                Report.DateEvenement = reportResponse.DateEvenement;
                Report.DateRapport = reportResponse.DateRapport;
                Report.TypeEvenementId = reportResponse.TypeEvenementId;
                Report.Description = reportResponse.Description;
                Report.CausesProbables = reportResponse.CausesProbables;
                Report.DangersIdentifies = reportResponse.DangersIdentifies;
                Report.CodeCategorieId = reportResponse.CodeCategorieId;
                Report.LieuOccurrence = reportResponse.LieuOccurrence;
                Report.RedacteurId = reportResponse.RedacteurId;
                Report.OperateurConcerneId = reportResponse.OperateurConcerneId;
                Report.PersonnePrincipaleId = reportResponse.PersonnePrincipaleId;
                Report.PhaseVolId = reportResponse.PhaseVolId;
                Report.IndiceRisqueId = reportResponse.IndiceRisqueId;
                Report.IndiceRisqueName = reportResponse.IndiceRisque?.Nom;
                Report.ActionsExploitant = reportResponse.ActionsExploitant;
                Report.ActionsAutorite = reportResponse.ActionsAutorite;
                Report.TraitementPns = reportResponse.TraitementPns;
                Report.StatutId = reportResponse.StatutId;
                Report.TypeRapportId = reportResponse.TypeRapportId;
                Report.Materiels = reportResponse.Materiels?.Select(m => new ReportMaterielCreateDto { MaterielCategorieId = m.MaterielCategorieId, ValeurDetail = m.ValeurDetail }).ToList() ?? new List<ReportMaterielCreateDto>();
                Report.AutresOperateursIds = reportResponse.AutresOperateurs?.Select(o => o.Id).ToList() ?? new List<int>();
                Report.AutresPersonnesIds = reportResponse.AutresPersonnes?.Select(p => p.Id).ToList() ?? new List<int>();
                Report.AccesUtilisateursIds = reportResponse.AccesUtilisateurs?.Select(u => u.Id).ToList() ?? new List<int>();

                Statuts = BuildAllowedStatuts(reportResponse.Statut?.Nom, TableauStatuts);

            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du rapport ID {Id} pour édition.", id);
                ErrorMessage = "Impossible de charger le rapport.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation du rapport ID {Id} pour édition.", id);
                ErrorMessage = "Erreur de traitement des données du rapport.";
            }

            int domaineId = Report.DomaineId ?? 0;
            _logger.LogInformation("DomaineId initial: {DomaineId}", domaineId);
            UsersByDomaineApiUrl = Url.Page("Edit", "UsersByDomaine", new { handler = "UsersByDomaine" }); 
            _logger.LogInformation("UsersByDomaineApiUrl généré: {Url}", UsersByDomaineApiUrl);

            return Page();
        }

        public async Task<IActionResult> OnGetUsersByDomaineAsync(int domaineId)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return new UnauthorizedResult();
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour le handler UsersByDomaine.");
                return new UnauthorizedResult();
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync($"api/Utilisateur/domaine/{domaineId}");
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Réponse de l'API UsersByDomain pour domaine {DomaineId}: {Content}", domaineId, responseContent);

                response.EnsureSuccessStatusCode();

                var users = await response.Content.ReadFromJsonAsync<List<IdNameDto>>();
                _logger.LogInformation("Utilisateurs trouvés pour domaine {DomaineId}: {Users}", domaineId, JsonSerializer.Serialize(users));
                return new JsonResult(users ?? new List<IdNameDto>());
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des utilisateurs pour le domaine {DomaineId}.", domaineId);
                return new JsonResult(new List<IdNameDto>()) { StatusCode = 500 };
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des utilisateurs pour le domaine {DomaineId}.", domaineId);
                return new JsonResult(new List<IdNameDto>()) { StatusCode = 500 };
            }
        }

        private async Task LoadAllMetadataAsync(HttpClient httpClient)
        {
            try
            {
                var response = await httpClient.GetAsync("api/Metadata/all");
                response.EnsureSuccessStatusCode();

                var globalMetadata = await response.Content.ReadFromJsonAsync<GlobalMetadataDto>();

                if (globalMetadata != null)
                {
                    Domaines = new SelectList(globalMetadata.Domaines.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    TypesEvenements = new SelectList(globalMetadata.TypesEvenements.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    CodesCategories = new SelectList(globalMetadata.CodesCategories.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    Redacteurs = new SelectList(globalMetadata.Redacteurs.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    OperateursConcernes = new SelectList(globalMetadata.OperateursConcernes.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    PersonnesPrincipales = new SelectList(globalMetadata.PersonnesPrincipales.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    PhasesVol = new SelectList(globalMetadata.PhasesVol.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    IndicesRisque = new SelectList(globalMetadata.IndicesRisque.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    TableauStatuts = globalMetadata.Statuts;
                    Statuts = new SelectList(globalMetadata.Statuts.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    TypesRapports = new SelectList(globalMetadata.TypesRapports.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    AutresOperateurs = new SelectList(globalMetadata.OperateursConcernes.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    AutresPersonnes = new SelectList(globalMetadata.PersonnesPrincipales.OrderBy(c => c.Nom), nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
                    RawMaterielCategories = globalMetadata.MaterielCategories;
                    QuestionMappings = new QuestionMappings
                    {
                        Gravite = globalMetadata.QuestionMappings.ContainsKey("Gravite") ? globalMetadata.QuestionMappings["Gravite"] : new List<QuestionMapping>(),
                        Probabilite = globalMetadata.QuestionMappings.ContainsKey("Probabilite") ? globalMetadata.QuestionMappings["Probabilite"] : new List<QuestionMapping>()
                    };
                }
                else
                {
                    _logger.LogWarning("Aucune donnée de métadonnées reçue de l'API /api/Metadata/all.");
                    Domaines = new SelectList(new List<SelectListItem>());
                    TypesEvenements = new SelectList(new List<SelectListItem>());
                    CodesCategories = new SelectList(new List<SelectListItem>());
                    Redacteurs = new SelectList(new List<SelectListItem>());
                    OperateursConcernes = new SelectList(new List<SelectListItem>());
                    PersonnesPrincipales = new SelectList(new List<SelectListItem>());
                    PhasesVol = new SelectList(new List<SelectListItem>());
                    IndicesRisque = new SelectList(new List<SelectListItem>());
                    Statuts = new SelectList(new List<SelectListItem>());
                    TypesRapports = new SelectList(new List<SelectListItem>());
                    AutresOperateurs = new SelectList(new List<SelectListItem>());
                    AutresPersonnes = new SelectList(new List<SelectListItem>());
                    RawMaterielCategories = new List<IdNameDto>();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des métadonnées depuis l'API.");
                Domaines = new SelectList(new List<SelectListItem>());
                TypesEvenements = new SelectList(new List<SelectListItem>());
                CodesCategories = new SelectList(new List<SelectListItem>());
                Redacteurs = new SelectList(new List<SelectListItem>());
                OperateursConcernes = new SelectList(new List<SelectListItem>());
                PersonnesPrincipales = new SelectList(new List<SelectListItem>());
                PhasesVol = new SelectList(new List<SelectListItem>());
                IndicesRisque = new SelectList(new List<SelectListItem>());
                Statuts = new SelectList(new List<SelectListItem>());
                TypesRapports = new SelectList(new List<SelectListItem>());
                AutresOperateurs = new SelectList(new List<SelectListItem>());
                AutresPersonnes = new SelectList(new List<SelectListItem>());
                RawMaterielCategories = new List<IdNameDto>();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API /api/Metadata/all.");
                Domaines = new SelectList(new List<SelectListItem>());
                TypesEvenements = new SelectList(new List<SelectListItem>());
                CodesCategories = new SelectList(new List<SelectListItem>());
                Redacteurs = new SelectList(new List<SelectListItem>());
                OperateursConcernes = new SelectList(new List<SelectListItem>());
                PersonnesPrincipales = new SelectList(new List<SelectListItem>());
                PhasesVol = new SelectList(new List<SelectListItem>());
                IndicesRisque = new SelectList(new List<SelectListItem>());
                Statuts = new SelectList(new List<SelectListItem>());
                TypesRapports = new SelectList(new List<SelectListItem>());
                AutresOperateurs = new SelectList(new List<SelectListItem>());
                AutresPersonnes = new SelectList(new List<SelectListItem>());
                RawMaterielCategories = new List<IdNameDto>();
            }
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de la mise à jour.");
                return RedirectToPage("/Login");
            }

            if (Report.RiskAssessment != null)
            {
                var allAnswers = Report.RiskAssessment.GraviteAnswers
                    .Select(a => a.AnswerValue)
                    .Concat(Report.RiskAssessment.ProbabiliteAnswers
                    .Select(a => a.AnswerValue));

                if (!allAnswers.Any() || allAnswers.All(string.IsNullOrEmpty))
                {
                    Report.RiskAssessment = null;
                }
            }

            if (Report.RiskAssessment == null)
            {
                foreach (var key in ModelState.Keys.ToList())
                {
                    if (key.Contains("RiskAssessment"))
                    {
                        ModelState.Remove(key);
                    }
                }
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            if (!ModelState.IsValid)
            {
                foreach (var entry in ModelState)
                {
                    if (entry.Value?.Errors.Count > 0)
                    {
                        _logger.LogError($"Erreur sur {entry.Key}: {string.Join(", ", entry.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                }

                await LoadAllMetadataAsync(httpClient);
                return Page();
            }

            _logger.LogInformation($"Données de rapport mises à jour: {JsonSerializer.Serialize(Report, new JsonSerializerOptions { WriteIndented = true })}");

            try
            {
                Report.Url = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/ReportOfUser";
                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(Report, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PutAsync($"api/Report/{id}", jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    var successContent = await response.Content.ReadAsStringAsync();
                    var successResult = JsonSerializer.Deserialize<SuccessResponseDto>(successContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    TempData["Success"] = true;
                    TempData["Message"] = successResult?.Message ?? "Rapport mis à jour avec succès.";
                    TempData["EmailStatus"] = JsonSerializer.Serialize(successResult?.EmailStatus);  
                    TempData["Warnings"] = JsonSerializer.Serialize(successResult?.Warnings ?? new List<string>()); 

                    return RedirectToPage("/ReportsByDomain", new { domaineId = Report.DomaineId, year = DateTime.Now.Year });
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();

                    ValidationProblemDetails? validationProblem = null;
                    try { validationProblem = JsonSerializer.Deserialize<ValidationProblemDetails>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                    if (validationProblem?.Errors != null)
                    {
                        foreach (var entry in validationProblem.Errors)
                        {
                            ModelState.AddModelError($"Report.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                        }
                    }
                    else
                    {
                        Dictionary<string, string[]>? simpleErrors = null;
                        try { simpleErrors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                        if (simpleErrors != null)
                        {
                            foreach (var entry in simpleErrors)
                            {
                                ModelState.AddModelError($"Report.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Erreur lors de la mise à jour: {response.StatusCode} - {errorContent}");
                        }
                    }

                    await LoadAllMetadataAsync(httpClient);
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API backend lors de la mise à jour du rapport ID {Id}.", id);
                ModelState.AddModelError(string.Empty, "Impossible de se connecter au serveur. Veuillez réessayer.");
                await LoadAllMetadataAsync(httpClient);
                return Page();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API lors de la mise à jour du rapport ID {Id}.", id);
                ModelState.AddModelError(string.Empty, "Erreur de traitement de la réponse du serveur.");
                await LoadAllMetadataAsync(httpClient);
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors de la mise à jour du rapport ID {Id}.", id);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue est survenue.");
                await LoadAllMetadataAsync(httpClient);
                return Page();
            }
        }

        private SelectList BuildAllowedStatuts(string? currentStatut, List<IdNameDto> allStatuts)
        {
            if (string.IsNullOrEmpty(currentStatut))
                return new SelectList(allStatuts, "Id", "Nom");

            var key = currentStatut.ToUpperInvariant();

            if (!Transitions.ContainsKey(key))
                return new SelectList(allStatuts, "Id", "Nom");

            var allowed = Transitions[key];

            var filtered = allStatuts
                .Where(s => allowed.Contains(s.Nom.ToUpperInvariant()))
                .ToList();

            return new SelectList(filtered, "Id", "Nom");
        }


    }
}