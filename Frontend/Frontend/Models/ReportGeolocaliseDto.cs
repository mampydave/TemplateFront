namespace Frontend.Models
{
    public class ReportGeolocaliseDto
    {
        public int Id { get; set; }
        public int DomaineId { get; set; }
        public string Reference { get; set; }
        public DateTime DateEvenement { get; set; }
        public string LieuOccurrence { get; set; }
        public string CouleurRisque { get; set; } 
        public string IndiceRisqueName { get; set; }
        public string DomaineName { get; set; } = string.Empty;
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public decimal? Altitude { get; set; }
    }
}
