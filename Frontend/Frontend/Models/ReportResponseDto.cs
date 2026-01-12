namespace Frontend.Models
{
    public class ReportResponseDto
    {
        public int Id { get; set; }
        public int? UtilisateurId { get; set; }
        public UtilisateurResponseDto? Utilisateur { get; set; }
        public int? DomaineId { get; set; }
        public DomaineResponseDto? Domaine { get; set; }
        public string? Reference { get; set; }
        public DateTime? DateRapport { get; set; }
        public int? TypeRapportId { get; set; }
        public TypeRapportResponseDto? TypeRapport { get; set; } 
        public string? RefNotification { get; set; }
        public DateTime? DateEvenement { get; set; }
        public int? TypeEvenementId { get; set; }
        public TypeEvenementResponseDto? TypeEvenement { get; set; } 
        public string? Description { get; set; }
        public string? CausesProbables { get; set; }
        public string? DangersIdentifies { get; set; }
        public int? CodeCategorieId { get; set; }
        public CodeCategorieResponseDto? CodeCategorie { get; set; } 
        public string? LieuOccurrence { get; set; }
        public int? RedacteurId { get; set; }
        public RedacteurResponseDto? Redacteur { get; set; } 
        public int? OperateurConcerneId { get; set; }
        public OperateurResponseDto? OperateurConcerne { get; set; } 
        public int? PersonnePrincipaleId { get; set; }
        public PersonneResponseDto? PersonnePrincipale { get; set; } 
        public int? PhaseVolId { get; set; }
        public PhaseVolResponseDto? PhaseVol { get; set; } 
        public int? IndiceRisqueId { get; set; }
        public IndiceRisqueResponseDto? IndiceRisque { get; set; } 
        public int? AcceptabiliteId { get; set; }
        public AcceptabiliteResponseDto? Acceptabilite { get; set; } 
        public string? ActionsExploitant { get; set; }
        public DateTime? EcheanceActionsExploitant { get; set; }
        public string? ActionsAutorite { get; set; }
        public string? TraitementPns { get; set; }
        public int? StatutId { get; set; }
        public StatutResponseDto? Statut { get; set; }
        public List<ReportMaterielResponseDto>? Materiels { get; set; } = new List<ReportMaterielResponseDto>();
        public List<OperateurResponseDto>? AutresOperateurs { get; set; } = new List<OperateurResponseDto>();
        public List<PersonneResponseDto>? AutresPersonnes { get; set; } = new List<PersonneResponseDto>();
        public List<UtilisateurResponseDto>? AccesUtilisateurs { get; set; } = new List<UtilisateurResponseDto>();
    }
}
