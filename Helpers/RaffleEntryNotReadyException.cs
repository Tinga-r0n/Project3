namespace RaffleWebApi.Helpers
{
    public class RaffleEntryNotReadyException : Exception
    {
        public RaffleEntryNotReadyException(string message) : base(message) { }
    }
}
