using Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Frontend.Pages
{
    public class GestionUserModel : PageModel
    {
        private readonly ILogger<GestionUserModel> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public GestionUserModel(ILogger<GestionUserModel> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public List<UtilisateurResponseDto> Utilisateurs { get; set; } = new();
        public List<IdNameDto> Roles { get; set; } = new();
        public List<IdNameDto> Domaines { get; set; } = new();

        [TempData]
        public string? Message { get; set; }

        [TempData]
        public bool IsSuccess { get; set; }

        [BindProperty (Name = "CreateDto")]
        public UtilisateurCreateDto CreateDto { get; set; } = new();

        [BindProperty (Name = "UpdateDto")]
        public UtilisateurUpdateDto UpdateDto { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                await LoadData();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement des utilisateurs");
                Message = "Erreur lors du chargement des données";
                IsSuccess = false;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostCreateUserAsync()
        {
            if (!User.Identity!.IsAuthenticated || string.IsNullOrEmpty(Request.Cookies["SDCPS_JWT_Token"]))
            {
                return RedirectToPage("/Login");
            }

            foreach (var key in ModelState.Keys.ToList())
            {
                if (key.StartsWith("UpdateDto.") || key.StartsWith("CreateUtilisateur."))
                {
                    ModelState.Remove(key);
                }
            }

            if (!ModelState.IsValid)
            {
                Message = "Veuillez corriger les erreurs du formulaire.";
                IsSuccess = false;
                await LoadData();
                return Page();
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                CreateDto.Url = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Login";
                _logger.LogInformation(
                    "Données de l'utilisateur à créer : {CreateDto}",
                    JsonSerializer.Serialize(CreateDto, new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    })
                );

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(CreateDto, new JsonSerializerOptions
                    {
                        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PostAsync("api/Utilisateur", jsonContent);
                if (response.IsSuccessStatusCode)
                {
                    Message = $"L'utilisateur {CreateDto.Prenom} {CreateDto.Nom} a été créé avec succès.";
                    IsSuccess = true;
                    _logger.LogInformation("Utilisateur créé avec succès : {Matricule}", CreateDto.Matricule);

                    CreateDto = new UtilisateurCreateDto();
                    await LoadData();
                    return Page();
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Échec de la création de l'utilisateur : {StatusCode}, {Error}", response.StatusCode, errorContent);
                    try
                    {
                        var errorData = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                        if (errorData != null && errorData.ContainsKey("errors"))
                        {
                            var errors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorData["errors"].ToString()!);
                            if (errors != null)
                            {
                                foreach (var error in errors)
                                {
                                    foreach (var errorMessage in error.Value)
                                    {
                                        ModelState.AddModelError($"CreateDto.{error.Key}", errorMessage);
                                    }
                                }
                            }
                        }
                        else if (errorData != null && errorData.ContainsKey("message"))
                        {
                            ModelState.AddModelError(string.Empty, errorData["message"]!.ToString()!);
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Échec de la création de l'utilisateur. Veuillez réessayer. {response.StatusCode}");
                        }
                    }
                    catch
                    {
                        ModelState.AddModelError(string.Empty, "Échec de la création de l'utilisateur. Veuillez réessayer.");
                    }

                    Message = "Erreur lors de la création de l'utilisateur";
                    IsSuccess = false;
                    await LoadData();
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de l'utilisateur {Matricule}", CreateDto.Matricule);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue s'est produite lors de la création");
                Message = "Une erreur inattendue s'est produite lors de la création";
                IsSuccess = false;
                await LoadData();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostUpdateUserAsync()
        {
            if (!User.Identity!.IsAuthenticated || string.IsNullOrEmpty(Request.Cookies["SDCPS_JWT_Token"]))
            {
                return RedirectToPage("/Login");
            }

            foreach (var key in ModelState.Keys.ToList())
            {
                if (key.StartsWith("CreateDto.") || key.StartsWith("CreateUtilosateur."))
                {
                    ModelState.Remove(key);
                }
            }

            if (!ModelState.IsValid)
            {
                Message = "Veuillez corriger les erreurs du formulaire.";
                IsSuccess = false;
                await LoadData();
                return Page();
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                var updatePayload = new UtilisateurUpdateDto
                {
                    Id = UpdateDto.Id,
                    Matricule = UpdateDto.Matricule,
                    Nom = UpdateDto.Nom,
                    Prenom = UpdateDto.Prenom,
                    Email = UpdateDto.Email,
                    RoleId = UpdateDto.RoleId,
                    DomaineId = UpdateDto.DomaineId,
                    MotDePasse = null
                };

                _logger.LogInformation(
                    "Données de l'utilisateur à modifier : {UpdatePayload}",
                    JsonSerializer.Serialize(updatePayload, new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    })
                );

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(updatePayload, new JsonSerializerOptions
                    {
                        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PutAsync($"api/Utilisateur/{UpdateDto.Id}", jsonContent);
                if (response.IsSuccessStatusCode)
                {
                    Message = $"L'utilisateur {UpdateDto.Prenom} {UpdateDto.Nom} a été modifié avec succès.";
                    IsSuccess = true;
                    _logger.LogInformation("Utilisateur modifié avec succès : {Id}", UpdateDto.Id);

                    UpdateDto = new UtilisateurUpdateDto();
                    await LoadData();
                    return Page();
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Échec de la modification de l'utilisateur : {StatusCode}, {Error}", response.StatusCode, errorContent);
                    try
                    {
                        var errorData = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                        if (errorData != null && errorData.ContainsKey("errors"))
                        {
                            var errors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorData["errors"].ToString()!);
                            if (errors != null)
                            {
                                foreach (var error in errors)
                                {
                                    foreach (var errorMessage in error.Value)
                                    {
                                        ModelState.AddModelError($"UpdateDto.{error.Key}", errorMessage);
                                    }
                                }
                            }
                        }
                        else if (errorData != null && errorData.ContainsKey("message"))
                        {
                            ModelState.AddModelError(string.Empty, errorData["message"]!.ToString()!);
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Échec de la modification de l'utilisateur. Veuillez réessayer. {response.StatusCode}");
                        }
                    }
                    catch
                    {
                        ModelState.AddModelError(string.Empty, "Échec de la modification de l'utilisateur. Veuillez réessayer.");
                    }

                    Message = "Erreur lors de la modification de l'utilisateur";
                    IsSuccess = false;
                    await LoadData();
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la modification de l'utilisateur {Id}", UpdateDto.Id);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue s'est produite lors de la modification");
                Message = "Une erreur inattendue s'est produite lors de la modification";
                IsSuccess = false;
                await LoadData();
                return Page();
            }
        }
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> OnPostToggleStatusAsync([FromQuery]int userId, [FromQuery] bool EstActive)
        {
            _logger.LogInformation("OnPostToggleStatusAsync appeller avec userId: {UserId}", userId);

            if (!User.Identity!.IsAuthenticated || string.IsNullOrEmpty(Request.Cookies["SDCPS_JWT_Token"]))
            {
                _logger.LogWarning("accee non autorise : authentication ou JWT token pour l' userId: {UserId} manquant", userId);
                return RedirectToPage("/Login");
            }

            if (userId <= 0)
            {
                _logger.LogWarning("Invalid userId reçue: {UserId}", userId);
                ModelState.AddModelError(string.Empty, "ID utilisateur invalide.");
                Message = "ID utilisateur invalide.";
                IsSuccess = false;
                await LoadData();
                return Page();
            }

            var accessToken = Request.Cookies["SDCPS_JWT_Token"];
            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            try
            {

                var newStatus = !EstActive;
                var endpoint = $"api/Utilisateur/activateOrdesactiveAccount/{userId}";

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(newStatus),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PatchAsync(endpoint, jsonContent);
                _logger.LogInformation("PATCH response reçue: StatusCode: {StatusCode}, ReasonPhrase: {ReasonPhrase}",
                    response.StatusCode, response.ReasonPhrase);

                if (response.IsSuccessStatusCode)
                {
                    string action = newStatus ? "activé" : "désactivé";
                    Message = $"Le compte de l'utilisateur a été {action} avec succès";
                    IsSuccess = true;
                    _logger.LogInformation("Utilisateur status toggled successfully: UserId: {UserId}, NewStatus: {NewStatus}",
                        userId, newStatus);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("erreur pour toggle utilisateur status: StatusCode: {StatusCode}, Error: {Error}",
                        response.StatusCode, errorContent);

                    try
                    {
                        var errorData = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                        if (errorData != null && errorData.ContainsKey("errors"))
                        {
                            var errors = JsonSerializer.Deserialize<Dictionary<string, string[]>>(errorData["errors"].ToString());
                            foreach (var error in errors)
                            {
                                foreach (var errorMessage in error.Value)
                                {
                                    ModelState.AddModelError(string.Empty, errorMessage);
                                }
                            }
                        }
                        else if (errorData != null && errorData.ContainsKey("message"))
                        {
                            ModelState.AddModelError(string.Empty, errorData["message"].ToString());
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, $"Échec du changement de statut (Code: {response.StatusCode}).");
                        }
                    }
                    catch
                    {
                        ModelState.AddModelError(string.Empty, "Erreur inattendue lors du changement de statut.");
                    }
                    Message = $"Échec du changement de statut (Code: {response.StatusCode}). Veuillez réessayer.";
                    IsSuccess = false;
                }

                await LoadData();
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception pendant toggle status for userId: {UserId}", userId);
                ModelState.AddModelError(string.Empty, "Une erreur inattendue s'est produite lors du changement de statut.");
                Message = "Une erreur inattendue s'est produite lors du changement de statut.";
                IsSuccess = false;
                await LoadData();
                return Page();
            }
        }

        private async Task LoadData()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                Response.Redirect("/Login");
                return;
            }

            var token = Request.Cookies["SDCPS_JWT_Token"];
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("JWT token is missing.");
                Utilisateurs = new List<UtilisateurResponseDto>();
                Roles = new List<IdNameDto>();
                Domaines = new List<IdNameDto>();
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("BackendApi");
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var response = await httpClient.GetAsync("api/Metadata/userRolesAndDomaines");
                if (response.IsSuccessStatusCode)
                {
                    var userJson = await response.Content.ReadAsStringAsync();
                    var responseData = JsonSerializer.Deserialize<GestionUtilisateurDto>(
                        userJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                    );

                    if (responseData != null)
                    {
                        Utilisateurs = responseData.Utilisateurs.ToList();
                        Roles = responseData.Roles.ToList();
                        Domaines = responseData.Domaines.ToList();
                    }
                    else
                    {
                        _logger.LogWarning("Échec de la désérialisation des données de l'API.");
                        Utilisateurs = new List<UtilisateurResponseDto>();
                        Roles = new List<IdNameDto>();
                        Domaines = new List<IdNameDto>();
                    }
                }
                else
                {
                    _logger.LogWarning("Échec de la requête API : {StatusCode}", response.StatusCode);
                    Utilisateurs = new List<UtilisateurResponseDto>();
                    Roles = new List<IdNameDto>();
                    Domaines = new List<IdNameDto>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement des données depuis l'API");
                Utilisateurs = new List<UtilisateurResponseDto>();
                Roles = new List<IdNameDto>();
                Domaines = new List<IdNameDto>();
            }
        }
    }
}