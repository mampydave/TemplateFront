namespace Frontend.Models
{
    public class IndiceRisqueResponseDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty; 
        public int? CouleurId { get; set; }
        public CouleurResponseDto? Couleur { get; set; }
    }
}
