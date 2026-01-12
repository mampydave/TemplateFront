using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

namespace Frontend.Pages
{
    public class CompteurModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CompteurModel> _logger;

        public int TotalReportCount { get; set; } = 0;
        public string ErrorMessage { get; set; }
        public SelectList Domaines { get; set; } = new SelectList(new List<SelectListItem>());
        public SelectList Annees { get; set; } = new SelectList(new List<SelectListItem>());
        public SelectList MoisDebutOptions { get; set; } = new SelectList(new List<SelectListItem>());
        public SelectList MoisFinOptions { get; set; } = new SelectList(new List<SelectListItem>());

        public int? SelectedDomaineId { get; set; }
        public string SelectedDomaineName { get; set; } = "Tous les domaines";
        public int SelectedAnnee { get; set; } = DateTime.Now.Year;
        public int MonthDebut { get; set; } = 1;
        public int MonthFin { get; set; } = 12;
        public string[] MonthNames { get; } = new[] { "Janvier", "Février", "Mars", "Avril", "Mai", "Juin", "Juillet", "Août", "Septembre", "Octobre", "Novembre", "Décembre" };

        public CompteurModel(IHttpClientFactory httpClientFactory, ILogger<CompteurModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task OnGetAsync(int? domaineId = null, int? annee = null, int? monthDebut = null, int? monthFin = null)
        {
            if (!User.Identity.IsAuthenticated)
            {
                Response.Redirect("/Login");
                return;
            }
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié.");
                Response.Redirect("/Login");
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            Domaines = new SelectList(new List<SelectListItem>());
            Annees = new SelectList(new List<SelectListItem>());
            MoisDebutOptions = new SelectList(new List<SelectListItem>());
            MoisFinOptions = new SelectList(new List<SelectListItem>());

            try
            {
                var domainResponse = await httpClient.GetAsync("api/Domaine");
                domainResponse.EnsureSuccessStatusCode();
                var domainJson = await domainResponse.Content.ReadAsStringAsync();
                var domainOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var domaines = JsonSerializer.Deserialize<List<IdNameDto>>(domainJson, domainOptions) ?? new List<IdNameDto>();

                if (domaines.Any())
                {
                    var allDomains = new List<IdNameDto> { new IdNameDto { Id = 0, Nom = "Tous les domaines" } };
                    allDomains.AddRange(domaines.OrderBy(d => d.Nom));
                    Domaines = new SelectList(allDomains, "Id", "Nom");
                    SelectedDomaineId = domaineId ?? 0;
                    SelectedDomaineName = allDomains.FirstOrDefault(d => d.Id == SelectedDomaineId.Value)?.Nom ?? "Tous les domaines";

                    if (roleClaim == "Utilisateur")
                    {
                        var domaineClaim = User.FindFirst("domaine")?.Value;
                        if (!string.IsNullOrEmpty(domaineClaim))
                        {
                            var userDomain = allDomains.FirstOrDefault(d => d.Nom == domaineClaim);
                            if (userDomain != null)
                            {
                                SelectedDomaineId = userDomain.Id;
                                SelectedDomaineName = userDomain.Nom;  
                                _logger.LogInformation($"Domaine utilisateur : {SelectedDomaineName}");
                            }
                            
                        }
                    }
                }
                else
                {
                    ErrorMessage = "Aucun domaine disponible.";
                    return; 
                }


                var currentYear = DateTime.Now.Year;
                var anneesList = Enumerable.Range(2010, DateTime.UtcNow.Year - 2010 + 6).ToList();
                Annees = new SelectList(anneesList);

                SelectedAnnee = annee ?? currentYear;

                MonthDebut = monthDebut ?? 1;
                MonthFin = monthFin ?? 12;

                var moisDebutOptions = new List<SelectListItem>();
                for (int i = 1; i <= 12; i++)
                {
                    moisDebutOptions.Add(new SelectListItem
                    {
                        Value = i.ToString(),
                        Text = MonthNames[i - 1],
                        Selected = MonthDebut == i
                    });
                }
                MoisDebutOptions = new SelectList(moisDebutOptions, "Value", "Text");

                var moisFinOptions = new List<SelectListItem>();
                for (int i = 1; i <= 12; i++)
                {
                    moisFinOptions.Add(new SelectListItem
                    {
                        Value = i.ToString(),
                        Text = MonthNames[i - 1],
                        Selected = MonthFin == i
                    });
                }
                MoisFinOptions = new SelectList(moisFinOptions, "Value", "Text");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des domaines.");
                ErrorMessage = "Impossible de charger les domaines.";
                return; 
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation des domaines.");
                ErrorMessage = "Erreur de traitement des données des domaines.";
                return;
            }

            try
            {
                var queryParams = string.Empty;
                if (SelectedDomaineId.HasValue && SelectedDomaineId.Value != 0)
                {
                    queryParams += $"?domaineId={SelectedDomaineId.Value}";
                }
                queryParams += $"{(string.IsNullOrEmpty(queryParams) ? "?" : "&")}annee={SelectedAnnee}";
                queryParams += $"{(string.IsNullOrEmpty(queryParams) ? "?" : "&")}monthDebut={MonthDebut}&monthFin={MonthFin}";

                var countResponse = await httpClient.GetAsync($"api/Report/count{queryParams}");
                countResponse.EnsureSuccessStatusCode();

                var countJson = await countResponse.Content.ReadAsStringAsync();
                TotalReportCount = JsonSerializer.Deserialize<int>(countJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var moisRange = $"{MonthNames[MonthDebut - 1]} - {MonthNames[MonthFin - 1]}";
                _logger.LogInformation("Compte total des rapports : {Count} (Domaine: {Domaine}, Année: {Annee}, Mois: {MoisRange})", TotalReportCount, SelectedDomaineName, SelectedAnnee, moisRange);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte total.");
                ErrorMessage = "Impossible de charger le compteur. Veuillez réessayer.";
                TotalReportCount = 0;
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var selectedDomaineIdStr = Request.Form["SelectedDomaineId"].ToString();
            int selectedDomaineId = string.IsNullOrEmpty(selectedDomaineIdStr) ? 0 : int.Parse(selectedDomaineIdStr);
            var selectedAnneeStr = Request.Form["SelectedAnnee"].ToString();
            int selectedAnnee = string.IsNullOrEmpty(selectedAnneeStr) ? DateTime.Now.Year : int.Parse(selectedAnneeStr);
            var monthDebutStr = Request.Form["MonthDebut"].ToString();
            int monthDebut = string.IsNullOrEmpty(monthDebutStr) ? 1 : int.Parse(monthDebutStr);
            var monthFinStr = Request.Form["MonthFin"].ToString();
            int monthFin = string.IsNullOrEmpty(monthFinStr) ? 12 : int.Parse(monthFinStr);

            var redirectUrl = "/Compteur";
            var paramSeparator = "?";
            if (selectedDomaineId != 0)
            {
                redirectUrl += $"{paramSeparator}domaineId={selectedDomaineId}";
                paramSeparator = "&";
            }
            redirectUrl += $"{paramSeparator}annee={selectedAnnee}";
            redirectUrl += $"&monthDebut={monthDebut}&monthFin={monthFin}";

            return Redirect(redirectUrl);
        }
    }
}