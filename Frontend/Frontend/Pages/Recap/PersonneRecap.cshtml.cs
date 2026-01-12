using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Frontend.Pages.Recap
{
    public class PersonneRecapModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PersonneRecapModel> _logger;

        public List<PersonneTotalRecapDto> PersonneData { get; set; }
        public string ErrorMessage { get; set; }
        public int SelectedYear { get; set; }
        public string? LieuOccurrence { get; set; }
        public List<int> AvailableYears { get; set; }

        public PersonneRecapModel(IHttpClientFactory httpClientFactory, ILogger<PersonneRecapModel> logger)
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

                var response = await httpClient.GetAsync($"api/Recap/personne-total-recap-raw?{queryParams}");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                PersonneData = JsonSerializer.Deserialize<List<PersonneTotalRecapDto>>(jsonContent, options);
                var recapJson = JsonSerializer.Serialize(PersonneData, new JsonSerializerOptions { WriteIndented = true });
                
                if (PersonneData == null)
                {
                    ErrorMessage = "Aucun donné disponible pour les personnes.";
                    return Page();
                }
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
