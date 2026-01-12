using Frontend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SDCPS.Dto;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Frontend.Pages
{
    [Authorize(Policy = "Admin")]
    public class CreateReportModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CreateReportModel> _logger;

        [BindProperty]
        public ReportCreateDto Report { get; set; } = new ReportCreateDto();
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
        public QuestionMappings QuestionMappings { get; set; } = new QuestionMappings();

        public CreateReportModel(IHttpClientFactory httpClientFactory, ILogger<CreateReportModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task OnGetAsync()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                RedirectToPage("/Login");
                return;
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];

            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors du chargement des listes.");
                RedirectToPage("/Login");
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            await LoadAllMetadataAsync(httpClient);

            UsersByDomaineApiUrl = Url.Page("CreateReport", "UsersByDomaine");
            

        }

        public async Task<JsonResult> OnGetUsersByDomaineAsync(int id)
        {
            if (!User.Identity!.IsAuthenticated)
            {
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                return new JsonResult(new { error = "Non authentifié." });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                return new JsonResult(new { error = "Token d'accès manquant." });
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync($"api/Utilisateur/domaine/{id}");

                response.EnsureSuccessStatusCode();

                string jsonContent = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var utilisateursDto = JsonSerializer.Deserialize<IEnumerable<UtilisateurResponseDto>>(jsonContent, options);

                if (utilisateursDto == null)
                {
                    _logger.LogError("Deserialization returned null for UtilisateurResponseDto. Check DTO structure and JSON content. DomaineId: {DomaineId}", id);
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    return new JsonResult(new { error = "Erreur de désérialisation côté serveur (DTO ne correspond pas au JSON)." });
                }

                var usersForDropdown = utilisateursDto.Select(u => new IdMailDto { Id = u.Id, Email = u.Email }).ToList();

                _logger.LogInformation("Utilisateurs chargés avec succès pour le domaine {DomaineId}. Count: {Count}", id, usersForDropdown.Count);
                return new JsonResult(usersForDropdown);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des utilisateurs du domaine {DomaineId} depuis l'API backend.", id);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                return new JsonResult(new { error = "Impossible de charger les utilisateurs." });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API utilisateur par domaine {DomaineId}.", id);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                return new JsonResult(new { error = "Erreur de traitement des données utilisateur." });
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
                    Statuts = new SelectList(globalMetadata.Statuts, nameof(IdNameDto.Id), nameof(IdNameDto.Nom));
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
                ModelState.AddModelError(string.Empty, "Impossible de charger les données du formulaire. Veuillez réessayer.");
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
                ModelState.AddModelError(string.Empty, "Erreur de traitement des données des métadonnées.");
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
        public async Task<IActionResult> OnPostAsync()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                RedirectToPage("/Login");
                return Page();
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                RedirectToPage("/Login");
                return Page();
            }

            if (!ModelState.IsValid)
            {
                await OnGetAsync();
                return Page();
            }

            _logger.LogInformation($"Données de rapport reçues: {JsonSerializer.Serialize(Report, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })}");

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                Report.Url = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/ReportOfUser";
                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(Report, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PostAsync("api/Report", jsonContent);

                int domainId = Report.DomaineId;

                if (response.IsSuccessStatusCode)
                {
                    var successContent = await response.Content.ReadAsStringAsync();
                    var successResult = JsonSerializer.Deserialize<SuccessResponseDto>(successContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    TempData["Success"] = true;
                    TempData["Message"] = successResult?.Message ?? "Rapport créé avec succès.";
                    TempData["EmailStatus"] = JsonSerializer.Serialize(successResult?.EmailStatus);  
                    TempData["Warnings"] = JsonSerializer.Serialize(successResult?.Warnings ?? new List<string>());  

                    return RedirectToPage("/ReportsByDomain", new { domaineId = domainId });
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
                            ModelState.AddModelError(string.Empty, $"Erreur lors de la soumission: {response.StatusCode} - {errorContent}");
                        }
                    }

                    await OnGetAsync();
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API backend.");
                ModelState.AddModelError(string.Empty, "Impossible de se connecter au serveur. Veuillez réessayer.");
                await OnGetAsync();
                return Page();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API.");
                ModelState.AddModelError(string.Empty, "Erreur de traitement de la réponse du serveur.");
                await OnGetAsync();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors de la soumission du rapport.");
                ModelState.AddModelError(string.Empty, "Une erreur inattendue est survenue.");
                await OnGetAsync();
                return Page();
            }
        }
    }
}
