namespace RaffleWebApi.Models
{
    public class SubmitWinners
    {
        public int draw_id { get; set; }
        public string? control_number { get; set; }
        public string? transaction_code { get; set;}
        public DateTime transaction_date { get; set; }
        public string? transaction_type { get; set; }
        public string? service_name { get; set; }
        public decimal amount_paid { get; set; }
        public string? customer_name { get; set; }
        public string? mobile_number { get; set;}
        public string? address {  get; set; }
        public string? branch_name { get; set; }
        public string? region_name { get; set; }
        public string? area_name { get; set; }
        public string? zone_name { get; set; }
    }
}
