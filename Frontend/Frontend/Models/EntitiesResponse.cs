namespace Frontend.Models
{
    public class EntitiesResponse
    {
        public List<IdNameDto> Items { get; set; } = new List<IdNameDto>();
        public int TotalCount { get; set; }
    }
}
