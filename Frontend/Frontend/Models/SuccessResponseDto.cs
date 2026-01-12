namespace Frontend.Models
{
    public class SuccessResponseDto
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public EmailStatusDto? EmailStatus { get; set; } 
        public List<string>? Warnings { get; set; } = new();
    }
}
