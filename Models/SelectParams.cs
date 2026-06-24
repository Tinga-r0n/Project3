namespace RaffleWebApi.Models
{
    public class SelectParams
    {
        public string transactionDate { get; set; }
        public string transactionEndDate { get; set; }
        public int count { get; set; }
        public int isNational { get; set; }
        public List<AreaProp> areaProp { get; set; }
        public List<RegionProp> regionProp { get; set; }
        public List<BranchProp> branchProp { get; set; }
        public List<ZoneProp> zoneProp { get; set; }

        public List<string> AreaName { get; set; }
        public List<string> RegionName { get; set; }
        public List<string> BranchName { get; set; }
        public List<string> ZoneCode { get; set; }

        public string transactionType { get; set; }
        public int serviceId { get; set; }
        public List<int> milyonaryoId { get; set; }

        public string promoType { get; set; }
        public string serviceName { get; set; }
        public class AreaProp { public string AreaName { get; set; } }
        public class RegionProp { public string RegionName { get; set; } }
        public class ZoneProp { public string ZoneCode { get; set; } }
        public class BranchProp { public string BranchName { get; set; } }
    }
}
