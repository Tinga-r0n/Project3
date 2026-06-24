using System.Data;

namespace RaffleWebApi.Models
{
    public class ReportsParam
    {
        public int draw_id { get; set; }
        public DateTime draw_date { get; set; }
        public bool isNational { get; set; }
        public bool hasZone { get; set; }
        public bool hasregion { get; set; }
        public bool hasArea { get; set; }
    }
}
