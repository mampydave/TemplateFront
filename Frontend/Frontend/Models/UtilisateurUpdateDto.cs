namespace Frontend.Models
{
    public class UtilisateurUpdateDto
    {
        public int Id { get; set; }
        public string? Matricule { get; set; }
        public string? Nom { get; set; }
        public string? Prenom { get; set; }
        public string? Email { get; set; }
        public string? MotDePasse { get; set; }
        public int? RoleId { get; set; }
        public int? DomaineId { get; set; }
    }
}
