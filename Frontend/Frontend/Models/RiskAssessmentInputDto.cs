namespace Frontend.Models
{
    public class RiskAssessmentInputDto
    {
        public List<QuestionnaireAnswerDto> GraviteAnswers { get; set; } = new List<QuestionnaireAnswerDto>();
        public List<QuestionnaireAnswerDto> ProbabiliteAnswers { get; set; } = new List<QuestionnaireAnswerDto>();
    }
}
