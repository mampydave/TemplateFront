namespace Frontend.Models
{
    public class GestionUtilisateurDto
    {
        public IEnumerable<UtilisateurResponseDto>? Utilisateurs { get; set; }
        public IEnumerable<IdNameDto> Roles { get; set; }
        public IEnumerable<IdNameDto> Domaines { get; set; }
    }
}
