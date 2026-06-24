namespace RaffleWebApi.Models
{
    public class UserReg
    {
        public int Id { get; set; }
        public string first_name { get; set; }
        public string middle_name { get; set; }
        public string last_name { get; set; }
        public string suffix { get; set; }
        public string email_address { get; set; }
        public string? status { get; set; }
        public string hash_key { get; set; }
    }

    public class ValidateParams 
    {
        public string email { get; set; }
        public string hashed_payload {  get; set; } 
    }
}
