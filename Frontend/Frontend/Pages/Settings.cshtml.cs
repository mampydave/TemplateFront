using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frontend.Pages
{

    public class SettingsModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<SettingsModel> _logger;

        public List<EntityConfiguration> EntityConfigurations { get; set; } = new();

        public SettingsModel(IHttpClientFactory httpClientFactory, ILogger<SettingsModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [Authorize(Policy = "AdminLecteur")]
        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            try
            {
                await LoadEntityConfigurations();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la configuration.");
                TempData["ErrorMessage"] = "Erreur lors du chargement de la configuration.";
                return Page();
            }
        }

        public async Task<JsonResult> OnGetLoadEntityDataAsync([FromQuery]string entityName, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            if (string.IsNullOrEmpty(entityName))
            {
                Response.StatusCode = 400;
                return new JsonResult(new { error = "Nom de l'entité requis" });
            }

            if (!User.Identity!.IsAuthenticated)
            {
                _logger.LogWarning("Utilisateur non authentifié pour l'entité: {EntityName}", entityName);
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Non authentifié." });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token JWT manquant pour l'entité: {EntityName}", entityName);
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Token d'accès manquant." });
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient("BackendApi");
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                var response = await httpClient.GetAsync($"api/Entities/{entityName}?page={page}&pageSize={pageSize}");
                response.EnsureSuccessStatusCode();

                var responseData = await response.Content.ReadFromJsonAsync<EntitiesResponse>();

                return new JsonResult(new { items = responseData?.Items ?? new List<IdNameDto>(), totalCount = responseData?.TotalCount ?? 0 });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des données pour l'entité {EntityName}", entityName);
                Response.StatusCode = (int)(ex.StatusCode);
                return new JsonResult(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors du chargement des données pour l'entité {EntityName}", entityName);
                Response.StatusCode = 500;
                return new JsonResult(new { error = "Erreur inattendue." });
            }
        }

        [Authorize(Policy = "Admin")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> OnPostSaveEntityAsync([FromQuery]string entityName, [FromBody] IdNameDto entity)
        {

            if (!User.Identity!.IsAuthenticated)
            {
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Non authentifié." });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Token d'accès manquant." });
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient("BackendApi");
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(entity, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = entity.Id == 0
                    ? await httpClient.PostAsync($"api/Entities/{entityName}", jsonContent)
                    : await httpClient.PutAsync($"api/Entities/{entityName}/{entity.Id}", jsonContent);

                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<IdNameDto>();
                return new JsonResult(result);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la sauvegarde de l'entité {EntityName}", entityName);
                Response.StatusCode = 500;
                return new JsonResult(new { error = "Erreur lors de la sauvegarde." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de la sauvegarde de l'entité {EntityName}", entityName);
                Response.StatusCode = 500;
                return new JsonResult(new { error = "Erreur inattendue." });
            }
        }

        [Authorize(Policy = "Admin")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> OnPostDeleteEntityAsync([FromQuery]string entityName,[FromQuery] int id)
        {
            _logger.LogInformation("EEoohh traverse le delete");
            if (!User.Identity!.IsAuthenticated)
            {
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Non authentifié." });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                Response.StatusCode = 401;
                return new JsonResult(new { error = "Token d'accès manquant." });
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient("BackendApi");
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                var response = await httpClient.DeleteAsync($"api/Entities/{entityName}/{id}");
                response.EnsureSuccessStatusCode();
                return new JsonResult(new { success = true });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression de l'entité {EntityName} avec l'ID {Id}", entityName, id);
                Response.StatusCode = 500;
                return new JsonResult(new { error = "Cet élement ne peut pas être supprimé" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de la suppression de l'entité {EntityName} avec l'ID {Id}", entityName, id);
                Response.StatusCode = 500;
                return new JsonResult(new { error = "Erreur inattendue." });
            }
        }

        [Authorize(Policy = "AdminLecteur")]
        private async Task LoadEntityConfigurations()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                Response.StatusCode = 401;
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                Response.StatusCode = 401;

            }
            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync("api/Entities/configurations");
                _logger.LogInformation("Chargement des configurations d'entité, statut de la réponse: {StatusCode}", response.StatusCode);
                _logger.LogInformation("Contenu de la réponse: {ResponseContent}", await response.Content.ReadAsStringAsync());
                response.EnsureSuccessStatusCode();
                EntityConfigurations = await response.Content.ReadFromJsonAsync<List<EntityConfiguration>>() ?? new List<EntityConfiguration>();
               
            }
            catch (Exception ex)
            {
                _logger.LogError("error dans le catch {ex}",ex);
                
            }
        }
    }
}