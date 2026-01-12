using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http;
using System.Net.Http.Headers;

namespace Frontend.Pages
{
    public class ProfileModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ProfileModel> _logger;

        public ProfileModel(IHttpClientFactory httpClientFactory, ILogger<ProfileModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [BindProperty(Name = "Utilisateur")]
        public UtilisateurUpdateDto Utilisateur { get; set; } = new();

        [BindProperty(Name = "PasswordInput")]
        public ChangePasswordInput PasswordInput { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public UtilisateurStatisticsDto Statistics { get; set; } = new();
        public List<UtilisateurActivityDto> RecentActivities { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                await LoadUserProfileAsync();
                await LoadUserProfileDetailsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement du profil.");
                ErrorMessage = "Erreur lors du chargement du profil.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostUpdateProfileAsync()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors de la mise à jour.");
                return RedirectToPage("/Login");
            }

            foreach (var key in ModelState.Keys.ToList())
            {
                if (key.StartsWith("PasswordInput.") || key.StartsWith("ChangePassword."))
                {
                    ModelState.Remove(key);
                }
            }

            if (!ModelState.IsValid)
            {
                foreach (var entry in ModelState)
                {
                    if (entry.Value?.Errors.Count > 0)
                    {
                        _logger.LogError($"Erreur sur {entry.Key}: {string.Join(", ", entry.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                }
                await LoadUserProfileDetailsAsync();
                return Page();
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {

                var updateDto = new UtilisateurUpdateDto
                {
                    Id = Utilisateur.Id,
                    Matricule = string.IsNullOrEmpty(Utilisateur.Matricule) ? null : Utilisateur.Matricule,
                    Nom = string.IsNullOrEmpty(Utilisateur.Nom) ? null : Utilisateur.Nom,
                    Prenom = string.IsNullOrEmpty(Utilisateur.Prenom) ? null : Utilisateur.Prenom,
                    Email = string.IsNullOrEmpty(Utilisateur.Email) ? null : Utilisateur.Email,
                    MotDePasse = null
                };

                _logger.LogInformation($"Données de l'utilisateur mises à jour: {JsonSerializer.Serialize(updateDto, new JsonSerializerOptions { WriteIndented = true })}");

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(updateDto, new JsonSerializerOptions
                    {
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                    }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PutAsync($"api/Utilisateur/{Utilisateur.Id}", jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    SuccessMessage = "Profil mis à jour avec succès.";
                    return RedirectToPage();
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ValidationProblemDetails? validationProblem = null;
                    try { validationProblem = JsonSerializer.Deserialize<ValidationProblemDetails>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                    if (validationProblem?.Errors != null)
                    {
                        foreach (var entry in validationProblem.Errors)
                        {
                            ModelState.AddModelError($"Utilisateur.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                        }
                    }
                    else
                    {
                        Dictionary<string, string[]>? simpleErrors = null;
                        try { simpleErrors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                        if (simpleErrors != null)
                        {
                            foreach (var entry in simpleErrors)
                            {
                                ModelState.AddModelError($"Utilisateur.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Erreur lors de la mise à jour: {response.StatusCode} - {errorContent}");
                        }
                    }

                    await LoadUserProfileDetailsAsync();
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API backend lors de la mise à jour de l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Impossible de se connecter au serveur. Veuillez réessayer.");
                await LoadUserProfileDetailsAsync();
                return Page();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API lors de la mise à jour de l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Erreur de traitement de la réponse du serveur.");
                await LoadUserProfileDetailsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors de la mise à jour de l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue est survenue.");
                await LoadUserProfileDetailsAsync();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostChangePasswordAsync()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Login");
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("Token d'accès manquant pour l'utilisateur authentifié lors du changement de mot de passe.");
                return RedirectToPage("/Login");
            }

            foreach (var key in ModelState.Keys.ToList())
            {
                if (key.StartsWith("Utilisateur.") || key.StartsWith("UpdateProfile."))
                {
                    ModelState.Remove(key);
                }
            }

            if (!ValidatePasswordChange())
            {
                await LoadUserProfileAsync();
                await LoadUserProfileDetailsAsync();
                return Page();
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {

                var updateDto = new UtilisateurUpdateDto
                {
                    Id = Utilisateur.Id,
                    MotDePasse = PasswordInput.NewPassword 
                };

                _logger.LogInformation($"Changement de mot de passe pour l'utilisateur ID {Utilisateur.Id}");

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(updateDto, new JsonSerializerOptions
                    {
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                    }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PutAsync($"api/Utilisateur/{Utilisateur.Id}", jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    PasswordInput = new ChangePasswordInput();
                    SuccessMessage = "Mot de passe modifié avec succès.";
                    return RedirectToPage();
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ValidationProblemDetails? validationProblem = null;
                    try { validationProblem = JsonSerializer.Deserialize<ValidationProblemDetails>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                    if (validationProblem?.Errors != null)
                    {
                        foreach (var entry in validationProblem.Errors)
                        {
                            ModelState.AddModelError($"PasswordInput.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                        }
                    }
                    else
                    {
                        Dictionary<string, string[]>? simpleErrors = null;
                        try { simpleErrors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }

                        if (simpleErrors != null)
                        {
                            foreach (var entry in simpleErrors)
                            {
                                ModelState.AddModelError($"PasswordInput.{entry.Key}", entry.Value.FirstOrDefault() ?? "Erreur de validation.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Erreur lors du changement de mot de passe: {response.StatusCode} - {errorContent}");
                        }
                    }

                    await LoadUserProfileAsync();
                    await LoadUserProfileDetailsAsync();
                    return Page();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur de connexion à l'API backend lors du changement de mot de passe pour l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Impossible de se connecter au serveur. Veuillez réessayer.");
                await LoadUserProfileAsync();
                await LoadUserProfileDetailsAsync();
                return Page();
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Erreur de désérialisation de la réponse de l'API lors du changement de mot de passe pour l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Erreur de traitement de la réponse du serveur.");
                await LoadUserProfileAsync();
                await LoadUserProfileDetailsAsync();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Une erreur inattendue est survenue lors du changement de mot de passe pour l'utilisateur ID {Id}.", Utilisateur.Id);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue est survenue.");
                await LoadUserProfileAsync();
                await LoadUserProfileDetailsAsync();
                return Page();
            }
        }

        private async Task LoadUserProfileAsync()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                Response.Redirect("/Login");
                return;
            }
            var token = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(token))
                return;

            var httpClient = _httpClientFactory.CreateClient("BackendApi"); 
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadJwtToken(token);
               
                int userId = int.Parse(jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value ?? "0");

                var response = await httpClient.GetAsync($"api/Utilisateur/{userId}");
                if (response.IsSuccessStatusCode)
                {
                    var userJson = await response.Content.ReadAsStringAsync();
                    Utilisateur = JsonSerializer.Deserialize<UtilisateurUpdateDto>(userJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    _logger.LogInformation($"Utilisateur chargé depuis l'API :  { JsonSerializer.Serialize(userJson, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull })}");
                }
                else
                {
                    _logger.LogWarning("Échec de la récupération des données utilisateur depuis l'API: {StatusCode}", response.StatusCode);
                    Utilisateur = new UtilisateurUpdateDto
                    {
                        Id = 0,
                        Matricule = "MAT001",
                        Nom = "",
                        Prenom = "",
                        Email = ""
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des données utilisateur depuis l'API.");
                Utilisateur = new UtilisateurUpdateDto
                {
                    Id = 0,
                    Matricule = "MAT001",
                    Nom = "",
                    Prenom = "",
                    Email = ""
                };
            }
        }


        private async Task LoadUserProfileDetailsAsync()
        {
            var token = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(token) || Utilisateur == null)
                return;

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadJwtToken(token);

                int userId = int.Parse(jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value ?? "0");

                var response = await httpClient.GetAsync($"api/Utilisateur/UserProfileDetails?userId={userId}");
                if (response.IsSuccessStatusCode)
                {
                    var profileDetailsJson = await response.Content.ReadAsStringAsync();
                    var profileDetails = JsonSerializer.Deserialize<UtilisateurProfileDetailsDto>(profileDetailsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (profileDetails != null)
                    {
                        Statistics = profileDetails.Statistics ?? new UtilisateurStatisticsDto
                        {
                            ReportsCreated = 0,
                            ActiveActions = 0,
                            DaysActive = 0,
                            LastLoginDate = DateTime.Now,
                            PasswordLastChanged = DateTime.Now.AddDays(-30)
                        };
                        RecentActivities = profileDetails.RecentActivities?.Select(a => new UtilisateurActivityDto
                        {
                            Type = a.Type,
                            Title = a.Title,
                            Description = a.Description,
                            Timestamp = a.Timestamp,
                            Icon = a.Icon
                        }).ToList() ?? new List<UtilisateurActivityDto>();
                        _logger.LogInformation("Détails du profil utilisateur chargés: {@ProfileDetails}", profileDetails);
                    }
                }
                else
                {
                    _logger.LogWarning("Échec de la récupération des détails du profil utilisateur: {StatusCode}", response.StatusCode);
                    Statistics = new UtilisateurStatisticsDto
                    {
                        ReportsCreated = 0,
                        ActiveActions = 0,
                        DaysActive = 0,
                        LastLoginDate = DateTime.Now,
                        PasswordLastChanged = DateTime.Now.AddDays(-30)
                    };
                    RecentActivities = new List<UtilisateurActivityDto>
                    {
                        new UtilisateurActivityDto
                        {
                            Type = ActivityType.Create,
                            Title = "Rapport créé",
                            Description = "Nouveau rapport d'incident #2024-001",
                            Timestamp = DateTime.Now.AddHours(-2),
                            Icon = "fas fa-plus"
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des détails du profil utilisateur.");
                Statistics = new UtilisateurStatisticsDto
                {
                    ReportsCreated = 0,
                    ActiveActions = 0,
                    DaysActive = 0,
                    LastLoginDate = DateTime.Now,
                    PasswordLastChanged = DateTime.Now.AddDays(-30)
                };
                RecentActivities = new List<UtilisateurActivityDto>
                {
                    new UtilisateurActivityDto
                    {
                        Type = ActivityType.Create,
                        Title = "Rapport créé",
                        Description = "Nouveau rapport d'incident #2024-001",
                        Timestamp = DateTime.Now.AddHours(-2),
                        Icon = "fas fa-plus"
                    }
                };
            }
        }

        private bool ValidatePasswordChange()
        {
            bool isValid = true;

            //if (string.IsNullOrEmpty(PasswordInput.CurrentPassword))
            //{
            //    ModelState.AddModelError("PasswordInput.CurrentPassword", "Le mot de passe actuel est obligatoire");
            //    isValid = false;
            //}

            if (string.IsNullOrEmpty(PasswordInput.NewPassword))
            {
                ModelState.AddModelError("PasswordInput.NewPassword", "Le nouveau mot de passe est obligatoire");
                isValid = false;
            }
            else if (PasswordInput.NewPassword.Length < 4)
            {
                ModelState.AddModelError("PasswordInput.NewPassword", "Le mot de passe doit contenir au moins 4 caractères");
                isValid = false;
            }

            if (PasswordInput.NewPassword != PasswordInput.ConfirmPassword)
            {
                ModelState.AddModelError("PasswordInput.ConfirmPassword", "Les mots de passe ne correspondent pas");
                isValid = false;
            }

            //if (PasswordInput.CurrentPassword == PasswordInput.NewPassword)
            //{
            //    ModelState.AddModelError("PasswordInput.NewPassword", "Le nouveau mot de passe doit être différent du mot de passe actuel");
            //    isValid = false;
            //}

            return isValid;
        }

        private static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

    }

}