using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frontend.Pages
{
    [Authorize(Policy = "All")]
    public class MapModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<MapModel> _logger;
       
        public List<ReportGeolocaliseDto> GeoReports { get; set; } = new List<ReportGeolocaliseDto>();
        public string ErrorMessage { get; set; }
        public AnalyzeAerodromeResponse AnalyzeResponse { get; set; }

        public MapModel(IHttpClientFactory httpClientFactory, ILogger<MapModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task OnGetAsync()
        {
            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                Response.Redirect("/Login");
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync("api/Report/Geolocalises");
                response.EnsureSuccessStatusCode();

                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                GeoReports = JsonSerializer.Deserialize<List<ReportGeolocaliseDto>>(jsonContent, options);

                _logger.LogInformation("Loaded {Count} geolocalized reports for the map.", GeoReports?.Count ?? 0);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des rapports géolocalisés pour la carte.");
                ErrorMessage = "Impossible de charger les données cartographiques. L'API backend est-elle opérationnelle?";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des données de carte.");
                ErrorMessage = "Erreur de traitement des données de l'API.";
            }
        }

        public async Task<JsonResult> OnPostAnalyzeAerodromeAsync(string oaciCode)
        {
            if (string.IsNullOrWhiteSpace(oaciCode))
            {
                return new JsonResult(new { success = false, message = "Le code OACI est requis." });
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                return new JsonResult(new { success = false, message = "Token d'authentification manquant." });
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                _logger.LogInformation("Début de l'analyse pour l'aérodrome {OaciCode} via frontend", oaciCode);

                var requestBody = new { UserMessage = (string)null };
                var jsonContent = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync($"api/AerodromeAnalysis/analyze/{oaciCode}", content);
                response.EnsureSuccessStatusCode();

                var resultJson = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Réponse backend brute pour {OaciCode} (premiers 100 chars) : {BodyPreview}", oaciCode, resultJson.Length > 100 ? resultJson.Substring(0, 100) + "..." : resultJson);

                AnalyzeAerodromeResponse result;
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                try
                {
                    result = JsonSerializer.Deserialize<AnalyzeAerodromeResponse>(resultJson, options);
                    if (result == null)
                    {
                        throw new JsonException("Désérialisation a retourné null.");
                    }
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogWarning(jsonEx, "Désérialisation JSON échouée pour {OaciCode} ; fallback au body brut.", oaciCode);

                    result = new AnalyzeAerodromeResponse
                    {
                        AnalysisText = resultJson.Trim(),
                        estNouveau = true  
                    };
                }

                return new JsonResult(new { success = true, analysisResult = result.AnalysisText, estNouveau = result.estNouveau });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur HTTP lors de l'analyse de l'aérodrome {OaciCode} via frontend", oaciCode);
                return new JsonResult(new { success = false, message = "Erreur de communication avec le backend." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'analyse de {OaciCode} via frontend", oaciCode);
                return new JsonResult(new { success = false, message = "Une erreur interne s'est produite." });
            }
        }
    }
}