namespace RaffleWebApi.Models
{
    public class PickParams
    {
        public int draw_id { get; set; }
        public int no_of_draws { get; set; }
        public int user_id {  get; set; }
        public string description { get; set; }
        public int prize_id { get; set; } 
    }

    public class PickEntries 
    {
        public int prize_id { get; set; }
        public List<Entries> Entries { get; set; }
    }

    public class Entries 
    {
        public int entry_id { get; set; }
    }
}
