using Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frontend.Pages
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<DetailsModel> _logger;

        public ReportResponseDto Report { get; set; }
        public string ErrorMessage { get; set; }
        public List<IdNameDto> MaterielCategories { get; set; } = new List<IdNameDto>();

        public DetailsModel(IHttpClientFactory httpClientFactory, ILogger<DetailsModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié.");
                return RedirectToPage("/Login");
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var response = await httpClient.GetAsync($"api/Report/{id}");
                response.EnsureSuccessStatusCode();

                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                Report = JsonSerializer.Deserialize<ReportResponseDto>(jsonContent, options);

                if (Report == null)
                {
                    ErrorMessage = "Rapport non trouvé.";
                    return Page();
                }

                if (MaterielCategories.Count == 0)
                {
                    var materielCategoriesResponse = await httpClient.GetAsync("api/MaterielCategorie");
                    materielCategoriesResponse.EnsureSuccessStatusCode();

                    var materielCategoriesJson = await materielCategoriesResponse.Content.ReadAsStringAsync();
                    MaterielCategories = JsonSerializer.Deserialize<List<IdNameDto>>(materielCategoriesJson, options) ?? new List<IdNameDto>();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du rapport ou des catégories de matériels ID {Id}.", id);
                ErrorMessage = "Impossible de charger les données.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation du rapport ou des catégories de matériels ID {Id}.", id);
                ErrorMessage = "Erreur de traitement des données.";
            }

            return Page();
        }
    }
}