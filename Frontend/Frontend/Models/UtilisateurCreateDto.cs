using System.ComponentModel.DataAnnotations;

namespace Frontend.Models
{
    public class UtilisateurCreateDto
    {
        [Required(ErrorMessage = "Le matricule est requis")]
        [StringLength(50, ErrorMessage = "Le matricule ne peut pas dépasser 50 caractères")]
        public string Matricule { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le nom est requis")]
        [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        [StringLength(100, ErrorMessage = "Le prénom ne peut pas dépasser 100 caractères")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Format d'email invalide")]
        [StringLength(255, ErrorMessage = "L'email ne peut pas dépasser 255 caractères")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est requis")]
        //[StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir entre 6 et 100 caractères")]
        public string MotDePasse { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le rôle est requis")]
        [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un rôle")]
        public int RoleId { get; set; }

        public int? DomaineId { get; set; }

        public string? Url { get; set; }
    }
}
