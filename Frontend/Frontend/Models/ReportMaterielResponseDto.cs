namespace Frontend.Models
{
    public class ReportMaterielResponseDto
    {
        public int Id { get; set; }
        public int ReportId { get; set; } 
        public int MaterielCategorieId { get; set; }
        public MaterielCategorieResponseDto? MaterielCategorie { get; set; } 
        public string? ValeurDetail { get; set; }
    }
}
