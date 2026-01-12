using System.ComponentModel.DataAnnotations;

namespace Frontend.Models
{
    public class ChangePasswordInput
    {
        //[Required(ErrorMessage = "Le mot de passe actuel est obligatoire")]
        //[Display(Name = "Mot de passe actuel")]
        //public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le nouveau mot de passe est obligatoire")]
        [StringLength(100, MinimumLength = 4, ErrorMessage = "Le mot de passe doit contenir entre 4 et 100 caractères")]
        [Display(Name = "Nouveau mot de passe")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmation du mot de passe est obligatoire")]
        [Compare("NewPassword", ErrorMessage = "Les mots de passe ne correspondent pas")]
        [Display(Name = "Confirmer le nouveau mot de passe")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
