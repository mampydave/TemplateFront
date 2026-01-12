using Frontend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Net; 
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Frontend.Pages
{
    public class LoginModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<LoginModel> _logger;

        [BindProperty]
        public LoginDto Input { get; set; } = new LoginDto();

        public string ErrorMessage { get; set; } = string.Empty;

        public LoginModel(IHttpClientFactory httpClientFactory, ILogger<LoginModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public void OnGet()
        {
            if (User.Identity is not null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin") || User.IsInRole("Lecteur"))
                {
                    Response.Redirect("/ReportsByDomain");

                }
                else
                {
                    Response.Redirect("/ReportOfUser");
                }
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {

                return Page();
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient("BackendApi");

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(Input),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PostAsync("api/Auth/Login", jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    var apiResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();

                    if (apiResponse != null && !string.IsNullOrEmpty(apiResponse.Token))
                    {
                        Response.Cookies.Append("SDCPS_JWT_Token", apiResponse.Token, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTimeOffset.UtcNow.AddHours(1)
                        });

                        var handler = new JwtSecurityTokenHandler();
                        var jwtToken = handler.ReadJwtToken(apiResponse.Token);

                        var claims = new List<Claim>();
                        claims.Add(new Claim(ClaimTypes.Name, jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value ?? ""));
                        claims.Add(new Claim(ClaimTypes.Role, jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value ?? ""));
                        claims.Add(new Claim("nom", jwtToken.Claims.FirstOrDefault(c => c.Type == "nom")?.Value ?? ""));
                        claims.Add(new Claim("prenom", jwtToken.Claims.FirstOrDefault(c => c.Type == "prenom")?.Value ?? ""));
                        claims.Add(new Claim("domaine", jwtToken.Claims.FirstOrDefault(c => c.Type == "domaine")?.Value ?? ""));
                        claims.Add(new Claim("clientIp", jwtToken.Claims.FirstOrDefault(c => c.Type == "clientIp")?.Value ?? ""));
                        claims.Add(new Claim("appareilDuclient", jwtToken.Claims.FirstOrDefault(c => c.Type == "appareilDuclient")?.Value ?? ""));
                        claims.Add(new Claim(ClaimTypes.Email, jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value ?? ""));

                        var claimsIdentity = new ClaimsIdentity(claims, "Cookies");

                        var authProperties = new AuthenticationProperties
                        {
                            IsPersistent = true,
                            AllowRefresh = true,
                            ExpiresUtc = jwtToken.ValidTo,
                            IssuedUtc = DateTimeOffset.UtcNow
                        };
                         var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                        await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(claimsIdentity), authProperties);

                        _logger.LogInformation("Utilisateur {Matricule} connect� avec succ�s.", Input.Matricule);
                        if (claimsPrincipal.IsInRole("Admin") || claimsPrincipal.IsInRole("Lecteur"))
                        {
                            return RedirectToPage("/ReportsByDomain");
                        }
                        else
                        {
                            return RedirectToPage("/ReportOfUser");
                        }

                    }
                    else
                    {
                        ErrorMessage = "R�ponse de l'API invalide ou token manquant.";
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("�chec de connexion pour {Matricule}. API a r�pondu avec le statut {StatusCode}: {ErrorContent}",
                                     Input.Matricule, response.StatusCode, errorContent);

                    if (response.StatusCode == HttpStatusCode.BadRequest)
                    {
                        var validationProblem = JsonSerializer.Deserialize<ValidationProblemDetails>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (validationProblem?.Errors != null)
                        {
                            foreach (var entry in validationProblem.Errors)
                            {
                                string modelStateKey = $"Input.{entry.Key}";
                                foreach (var errorMessage in entry.Value)
                                {
                                    ModelState.AddModelError(modelStateKey, errorMessage);
                                }
                            }
                        }
                        else
                        {
                            ErrorMessage = "Erreur de validation de l'API.";
                        }
                    }
                    else if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        ErrorMessage = "Identifiants invalides.";
                    }
                    else
                    {
                        ErrorMessage = $"Erreur lors de la connexion : {response.StatusCode}. Veuillez r�essayer.";
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion � l'API backend lors de la connexion pour {Matricule}.", Input.Matricule);
                ErrorMessage = "Impossible de se connecter au serveur API. Veuillez r�essayer plus tard.";
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de d�s�rialisation de la r�ponse de l'API lors de la connexion pour {Matricule}.", Input.Matricule);
                ErrorMessage = "Erreur de traitement de la r�ponse du serveur API.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors de la connexion pour {Matricule}.", Input.Matricule);
                ErrorMessage = "Une erreur inattendue est survenue.";
            }

            return Page();
        }
    }
}