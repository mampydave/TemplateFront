using System.ComponentModel.DataAnnotations;

namespace Frontend.Models
{
    public class ReportMaterielCreateDto
    {
        [Required]
        public int MaterielCategorieId { get; set; }
        public string? ValeurDetail { get; set; }
    }
}
