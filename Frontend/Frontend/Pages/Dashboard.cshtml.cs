using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Frontend.Pages
{
    public class DashboardModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<DashboardModel> _logger;
        public RecapDashboardDto RecapDashboard { get; set; }
        public string ErrorMessage { get; set; }
        public int SelectedYear { get; set; }
        public string? LieuOccurrence { get; set; }
        public List<int> AvailableYears { get; set; } 

        public DashboardModel(IHttpClientFactory httpClientFactory, ILogger<DashboardModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(int? year, string? lieuOccurrence)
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


            SelectedYear = year ?? DateTime.UtcNow.Year;
            LieuOccurrence = lieuOccurrence;

            AvailableYears = Enumerable.Range(2010, DateTime.UtcNow.Year - 2010 + 6).ToList();

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var queryParams = $"year={SelectedYear}";
                if (!string.IsNullOrEmpty(lieuOccurrence))
                {
                    queryParams += $"&lieuOccurrence={Uri.EscapeDataString(lieuOccurrence)}";
                }

                var response = await httpClient.GetAsync($"api/Recap/dashboard?{queryParams}");
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                {
                    _logger.LogInformation("Aucune donnée disponible pour l'année {Year}.", SelectedYear);
                    ErrorMessage = year.HasValue ? $"Aucun récapitulatif disponible pour l'année {SelectedYear}." : "Aucun récapitulatif disponible.";
                    RecapDashboard = new RecapDashboardDto(); 
                    return Page();
                }

                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(jsonContent))
                {
                    _logger.LogWarning("La réponse de l'API pour l'année {Year} est vide.", SelectedYear);
                    ErrorMessage = year.HasValue ? $"Aucune donnée reçue pour l'année {SelectedYear}." : "Aucune donnée reçue.";
                    RecapDashboard = new RecapDashboardDto();
                    return Page();
                }

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                RecapDashboard = JsonSerializer.Deserialize<RecapDashboardDto>(jsonContent, options);
                if (RecapDashboard == null)
                {
                    _logger.LogWarning("La désérialisation a retourné null pour l'année {Year}.", SelectedYear);
                    ErrorMessage = year.HasValue ? $"Aucun récapitulatif disponible pour l'année {SelectedYear}." : "Aucun récapitulatif disponible.";
                    RecapDashboard = new RecapDashboardDto();
                    return Page();
                }

                var recapJson = JsonSerializer.Serialize(RecapDashboard, new JsonSerializerOptions { WriteIndented = true });

            }
            catch (HttpRequestException ex)
            {
                ErrorMessage = "Impossible de charger les données du serveur.";
            }
            catch (JsonException ex)
            {

                ErrorMessage = "Erreur du traitement de données reçues du serveur.";
            }

            return Page();
        }
    }
}