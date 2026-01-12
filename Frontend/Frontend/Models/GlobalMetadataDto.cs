using Frontend.Pages;
using SDCPS.Dto;

namespace Frontend.Models
{
    public class GlobalMetadataDto
    {
        public List<IdNameDto> Domaines { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> TypesEvenements { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> CodesCategories { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> Redacteurs { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> OperateursConcernes { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> PersonnesPrincipales { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> PhasesVol { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> IndicesRisque { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> Statuts { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> TypesRapports { get; set; } = new List<IdNameDto>();
        public List<IdNameDto> MaterielCategories { get; set; } = new List<IdNameDto>();
        public List<IdMailDto> AccesUtilisateurs { get; set; } = new List<IdMailDto>();
        public Dictionary<string, List<QuestionMapping>> QuestionMappings { get; set; }
    }
}
