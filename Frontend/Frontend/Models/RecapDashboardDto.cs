namespace Frontend.Models
{
    public class RecapDashboardDto
    {
        public IEnumerable<EvenementRecapRawDto> EvenementRecapRaw { get; set; }
        public IEnumerable<TypeEvenementRecapRawDto> TypeEvenementRecapRaw { get; set; }
        public IEnumerable<TypeRapportRecapRawDto> TypeRapportRecapRaw { get; set; }
        public IEnumerable<RedacteurRecapRawDto> RedacteurRecapRaw { get; set; }
        public IEnumerable<StatutRecapRawDto> StatutRecapRaw { get; set; }
        public IEnumerable<AcceptabiliteRecapRawDto> AcceptabiliteRecapRaw { get; set; }
        public IEnumerable<OperateurTotalRecapDto> OperateurTotalRecap { get; set; }
        public IEnumerable<PersonneTotalRecapDto> PersonneTotalRecap { get; set; }
        public IEnumerable<IndiceRisqueRecapRawDto> IndiceRisqueRecapRaw { get; set; }
    }
}
