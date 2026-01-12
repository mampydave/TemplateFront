using System.ComponentModel.DataAnnotations;

namespace Frontend.Models
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Le matricule d'utilisateur est requis.")]
        public string Matricule { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est requis.")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; } = string.Empty;
    }
}
