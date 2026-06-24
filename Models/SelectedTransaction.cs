namespace RaffleWebApi.Models
{
    public class SelectedTransaction
    {
        public int draw_id { get; set; }
        public string? control_number { get; set; }
        public string? branch_name { get; set; }
        public string? transaction_code { get; set; } 
        public DateTime? transaction_date { get; set; }
        public string? customer_name { get; set; }
        public decimal? customer_charge { get; set; }
        public string? address { get; set; }
        public string? mobile_number { get; set; }
        public string? zone_name { get; set; }
        public string? region_name { get; set; }
        public string? area_name { get; set; }
        public decimal? amount_paid { get; set; }
        public string? currency { get; set; }
        public string? operator_id { get; set; }
        public string? service_name { get; set; }
        public string? transaction_type { get; set; }
        public string? promo_type { get; set; }
        public string ckyc_id { get; set; }

    }
    public class ServiceProgress
    {
        public int serviceId { get; set; }
        public string systemType { get; set; }
        public string status { get; set; }
        public string message { get; set; }
    }
    public class DrawProgressResponse
    {
        public List<ServiceProgress> ProgressUpdates { get; set; }
        public List<SelectedTransaction> Transactions { get; set; }
    }

}
