using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Frontend.Pages
{
    [Authorize(Policy ="Utilisateur")]
    public class ActionOfUserModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ActionOfUserModel> _logger;

        [BindProperty]
        public UpdateReportActionsDto Actions { get; set; }

        public SelectList References { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public int? SelectedReportId { get; set; }

        public ActionOfUserModel(IHttpClientFactory httpClientFactory, ILogger<ActionOfUserModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];

            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors du chargement des listes.");
                return RedirectToPage("/Login");
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            await LoadReferencesAsync(httpClient);
            
            if (id.HasValue && id > 0)
            {
                SelectedReportId = id;
            }
            
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }
            var accessToken = Request.Cookies["SDCPS_JWT_Token"];

            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors du chargement des listes.");
                return RedirectToPage("/Login");
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            if (!id.HasValue || id <= 0)
            {
                ErrorMessage = "Veuillez sélectionner un rapport avant de soumettre le formulaire.";
                await LoadReferencesAsync(httpClient);
                return Page();
            }

            if (!ModelState.IsValid)
            {
                await LoadReferencesAsync(httpClient);
                return Page();
            }

            try
            {
                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(Actions, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
                    Encoding.UTF8,
                    "application/json"
                );
                var response = await httpClient.PutAsync($"api/Report/{id}/actions", jsonContent);
                _logger.LogInformation($"statuts : {response}");
                if (response.IsSuccessStatusCode)
                {

                    var successContent = await response.Content.ReadAsStringAsync();
                    var successResult = JsonSerializer.Deserialize<SuccessResponseDto>(successContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    TempData["Success"] = true;
                    TempData["Message"] = successResult?.Message ?? "Les actions du rapport ont été mises à jour avec succès.";
                    TempData["EmailStatus"] = JsonSerializer.Serialize(successResult?.EmailStatus);  
                    TempData["Warnings"] = JsonSerializer.Serialize(successResult?.Warnings ?? new List<string>());  

                    await LoadReferencesAsync(httpClient);
                    return RedirectToPage("/Details", new { id = id });
                }
                else
                {

                    var errorContent = await response.Content.ReadAsStringAsync();

                    var simpleError = JsonSerializer.Deserialize<Dictionary<string, string>>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (simpleError != null && simpleError.TryGetValue("error", out var errorMsg))
                    {
                        ErrorMessage = errorMsg;
                    }
                    else
                    {
                        ValidationProblemDetails? validationProblem = null;
                        try { validationProblem = JsonSerializer.Deserialize<ValidationProblemDetails>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                        if (validationProblem?.Errors != null)
                        {
                            foreach (var entry in validationProblem.Errors)
                            {
                                ModelState.AddModelError($"Actions.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                            }
                        }
                        else
                        {
                            ErrorMessage = $"Erreur lors de la mise à jour des actions : {response.StatusCode}. Détails : {errorContent}";
                        }
                    }

                    await LoadReferencesAsync(httpClient);
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                ErrorMessage = "Erreur lors de la communication avec le serveur pour la mise à jour.";
                _logger.LogError(ex, "Erreur HTTP lors de la mise à jour des actions.");
                await LoadReferencesAsync(httpClient);
                return Page();
            }
            catch (JsonException ex)
            {
                ErrorMessage = "Erreur de sérialisation des données pour la mise à jour.";
                _logger.LogError(ex, "Erreur JSON lors de la mise à jour des actions du rapport {Id}.", id);
                await LoadReferencesAsync(httpClient);
                return Page();
            }
            catch (Exception ex)
            {
                ErrorMessage = "Une erreur inattendue est survenue lors de la mise à jour.";
                _logger.LogError(ex, "Erreur inattendue lors de la mise à jour des actions du rapport {Id}.", id);
                await LoadReferencesAsync(httpClient);
                return Page();
            }
        }

        private async Task LoadReferencesAsync(HttpClient httpClient)
        {
            try
            {
                var response = await httpClient.GetAsync("api/Report/Reference");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var references = JsonSerializer.Deserialize<List<ReportReferenceDto>>(jsonContent, options);

                if (references != null && references.Any())
                {
                    References = new SelectList(references.OrderByDescending(r => r.Id), "Id", "Reference");
                }
                else
                {
                    References = new SelectList(Enumerable.Empty<SelectListItem>());
                }
            }
            catch (Exception ex)
            {
                References = new SelectList(Enumerable.Empty<SelectListItem>());
                ErrorMessage = "Impossible de charger les références des rapports. Veuillez réessayer plus tard.";
            }
        }
    }
}