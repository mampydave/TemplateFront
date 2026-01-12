using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace Frontend.Pages
{
    public class LogoutModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LogoutModel> _logger;

        public LogoutModel(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<LogoutModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var token = Request.Cookies["SDCPS_JWT_Token"]; 

            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var httpClient = _httpClientFactory.CreateClient("BackendApi");
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    var response = await httpClient.PostAsync("api/Auth/logout", null);

                    if (!response.IsSuccessStatusCode)
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($"Erreur de connexion API lors de la déconnexion: {ex.Message}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Erreur inattendue lors de l'appel API de déconnexion: {ex.Message}");
                }
            }

            await HttpContext.SignOutAsync("Cookies");

            Response.Cookies.Delete("SDCPS_JWT_Token");

            return RedirectToPage("/Login");
        }

    }
}