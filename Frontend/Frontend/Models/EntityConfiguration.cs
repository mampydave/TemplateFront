namespace Frontend.Models
{
    public class EntityConfiguration
    {
        public string EntityName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ApiEndpoint { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public int ActiveCount { get; set; }
        public int RecentCount { get; set; }
        public DateTime? LastModified { get; set; }
    }
}
