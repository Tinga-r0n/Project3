using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RaffleWebApi.Models
{
    public class raffleEntry
    {
        public int Id { get; set; }
        public string full_name { get; set; }
        public string reference_no { get; set; }
        public string transaction_type { get; set; }

        public string service_name { get; set; }
        public string address { get; set; }
        public decimal amount { get; set; }
        public string contact_no { get; set; }
        public string transaction_date { get; set; }
        public string policy { get; set; }
        public string promo_type { get; set; }
    }

    public class PromoUploadDto
    {
        public IFormFile? File { get; set; }

        public string Caption { get; set; }

        public string Description { get; set; }

        public string Service { get; set; }
    }
    public class PromoUpload
    {
        public int Id { get; set; }
        public string Caption { get; set; }
        public string ImagePath { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // --- ADD THIS DTO MODEL CLASS TO HANDLE JSON PAYLOADS ---
    public class PromoTextUpdateDto
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public string Service { get; set; }
    }

    public class PromoJsonDto
    {
        public string Caption { get; set; } = string.Empty;

        private string _description = string.Empty;

        [JsonPropertyName("Description")]
        public string Description
        {
            get => _description;
            // Restores the percent-encoded string from the FE back to human-readable text
            set => _description = string.IsNullOrEmpty(value) ? value : System.Net.WebUtility.UrlDecode(value);
        }

        public string Service { get; set; } = string.Empty;
        public string? Base64File { get; set; }
        public string? FileName { get; set; }
    }
}
