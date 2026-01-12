namespace Frontend.Models
{
    public class EmailStatusDto
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public List<string>? FailedRecipients { get; set; } = new();
        public int TotalRecipients { get; set; }
        public int SuccessfulRecipients { get; set; }
    }
}
