namespace Frontend.Models
{
    public class ReportMinimalDto
    {
        public int Id { get; set; }
        public string Reference { get; set; }
        public DateTime? DateEvenement { get; set; }
        public TypeEvenementResponseDto TypeEvenement { get; set; }
        public string Description { get; set; }
        public IndiceRisqueResponseDto IndiceRisque { get; set; }
        public StatutResponseDto Statut { get; set; }
        public DomaineResponseDto Domaine { get; set; }
        public CodeCategorieResponseDto CodeCategorie { get; set; }
        public string LieuOccurrence { get; set; }
    }
}
