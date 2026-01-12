using System.ComponentModel.DataAnnotations;

namespace Frontend.Models
{
    public class ReportUpdateDto
    {
        [Required]
        public int Id { get; set; }
        public int? UtilisateurId { get; set; }
        public int? DomaineId { get; set; }
        public string? RefNotification { get; set; }
        public DateTime? DateEvenement { get; set; }
        public DateTime? DateRapport { get; set; }
        public int? TypeEvenementId { get; set; }
        public string? Description { get; set; }
        public string? CausesProbables { get; set; }
        public string? DangersIdentifies { get; set; }
        public int? CodeCategorieId { get; set; }
        public string? LieuOccurrence { get; set; }
        public int? RedacteurId { get; set; }
        public int? OperateurConcerneId { get; set; }
        public int? PersonnePrincipaleId { get; set; }
        public int? PhaseVolId { get; set; }
        public int? IndiceRisqueId { get; set; }
        public string? IndiceRisqueName { get; set; }
        public string? ActionsExploitant { get; set; }
        public string? ActionsAutorite { get; set; }
        public string? TraitementPns { get; set; }
        public int? StatutId { get; set; }
        public int? TypeRapportId { get; set; }
        public List<ReportMaterielCreateDto>? Materiels { get; set; } = new List<ReportMaterielCreateDto>();
        public List<int>? AutresOperateursIds { get; set; } = new List<int>();
        public List<int>? AutresPersonnesIds { get; set; } = new List<int>();
        public List<int>? AccesUtilisateursIds { get; set; } = new List<int>();
        public RiskAssessmentInputDto? RiskAssessment { get; set; }
        public string? Url { get; set; }


    }
}
