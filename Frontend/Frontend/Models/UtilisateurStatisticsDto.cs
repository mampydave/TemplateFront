namespace Frontend.Models
{
    public class UtilisateurStatisticsDto
    {
        public int ReportsCreated { get; set; }
        public int ReportsInvolved { get; set; }
        public int ActiveActions { get; set; }
        public int DaysActive { get; set; } 
        public DateTime LastLoginDate { get; set; } 
        public DateTime PasswordLastChanged { get; set; }
    }
}
