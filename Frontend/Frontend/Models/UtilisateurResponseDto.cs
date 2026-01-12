namespace Frontend.Models 
{ 
    public class UtilisateurResponseDto
    {
        public int Id { get; set; }
        public string Matricule { get; set; } = string.Empty;
        public string Nom { get; set; } = string.Empty;
        public string Prenom { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EstActive { get; set; }
        public int RoleId { get; set; }
        public string NomRole { get; set; } = string.Empty;
        public int? DomaineId { get; set; }
        public string? NomDomaine { get; set; }
    }
}
