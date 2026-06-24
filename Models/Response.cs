namespace RaffleWebApi.Models
{
    public class Response
    {
        public int code { get; set; }
        public string message { get; set; }
        public object data { get; set; }

        // Add these to help with progress tracking
        public int service_id { get; set; }
        public string system_type { get; set; }
    }

}
