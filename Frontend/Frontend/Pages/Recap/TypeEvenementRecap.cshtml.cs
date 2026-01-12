using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Frontend.Pages.Recap
{
    public class TypeEvenementRecapModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<TypeEvenementRecapModel> _logger;

        public List<TypeEvenementRecapRawDto> TypeEvenementData { get; set; }
        public string ErrorMessage { get; set; }
        public int SelectedYear { get; set; }
        public string? LieuOccurrence { get; set; }
        public List<int> AvailableYears { get; set; }
        public TypeEvenementRecapModel(IHttpClientFactory httpClientFactory, ILogger<TypeEvenementRecapModel> logger)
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

                var response = await httpClient.GetAsync($"api/Recap/typeevenement-recap-raw?{queryParams}");
                response.EnsureSuccessStatusCode();
                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                TypeEvenementData = JsonSerializer.Deserialize<List<TypeEvenementRecapRawDto>>(jsonContent, options);
                var recapJson = JsonSerializer.Serialize(TypeEvenementData, new JsonSerializerOptions { WriteIndented = true });

                if (TypeEvenementData == null)
                {
                    ErrorMessage = "Aucun donné disponible pour les type d'evenements.";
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
