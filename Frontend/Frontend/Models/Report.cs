namespace Frontend.Models
{
    public class Report
    {
        public int Id { get; set; }
        public string Reference { get; set; }
        public DateTime? DateEvenement { get; set; }
        public string TypeEvenement { get; set; }
        public string Description { get; set; }
        public string IndiceRisque { get; set; }
        public string Statut { get; set; }
        public string Domaine { get; set; }
        public string CodeCategorie { get; set; }
        public string LieuOccurrence { get; set; }
    }
}
