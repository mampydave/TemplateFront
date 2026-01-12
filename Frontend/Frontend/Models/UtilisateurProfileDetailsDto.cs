namespace Frontend.Models
{
    public class UtilisateurProfileDetailsDto
    {
        public UtilisateurStatisticsDto Statistics { get; set; }
        public List<UtilisateurActivityDto> RecentActivities { get; set; }
    }
}
