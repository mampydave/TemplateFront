namespace Frontend.Models
{
    public class UtilisateurActivityDto
    {
        public ActivityType Type { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }
        public string Icon { get; set; }
        public string GetTimeAgo(DateTime currentTime)
        {
            var timeSpan = currentTime - Timestamp;

            if (timeSpan.TotalMinutes < 60)
                return $"Il y a {(int)timeSpan.TotalMinutes} minute{((int)timeSpan.TotalMinutes > 1 ? "s" : "")}";

            if (timeSpan.TotalHours < 24)
                return $"Il y a {(int)timeSpan.TotalHours} heure{((int)timeSpan.TotalHours > 1 ? "s" : "")}";

            if (timeSpan.TotalDays < 30)
                return $"Il y a {(int)timeSpan.TotalDays} jour{((int)timeSpan.TotalDays > 1 ? "s" : "")}";

            return Timestamp.ToString("dd/MM/yyyy à HH:mm");
        }

        public string GetActivityClass()
        {
            return Type switch
            {
                ActivityType.Create => "create",
                ActivityType.Edit => "edit",
                ActivityType.Login => "login",
                ActivityType.Logout => "logout",
                ActivityType.View => "view",
                ActivityType.Delete => "delete",
                _ => "default"
            };
        }
    }
}
