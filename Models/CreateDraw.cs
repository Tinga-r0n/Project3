using System;
using System.Collections.Generic;

namespace RaffleWebApi.Models
{
    public class CreateDraw
    {
        // Changed to DateTime to fix the 400 Conversion Error
        public DateTime dateCreated { get; set; }
        public string controlNumber { get; set; }
        public string drawName { get; set; }
        public int user_id { get; set; }
        public List<int> service_id { get; set; }
        public List<string> service_name { get; set; }
        public List<int> type_id { get; set; }
        public List<string> transaction_type { get; set; }
        public List<string> system_type { get; set; }
        public bool isNationalDraw { get; set; }
        public string promo_type { get; set; }
        public bool hasSelectedZone { get; set; }
        public List<Zone>? ZoneProp { get; set; }
        public bool hasSelectedRegion { get; set; }
        public List<Region>? RegionProp { get; set; }
        public bool hasSelectAreacode { get; set; }
        public List<Area>? AreaProp { get; set; }
        public bool hasSelectedBranch { get; set; }
        public List<Branch>? BranchProp { get; set; }
        public TrasactionPeriod trasactionPeriod { get; set; }
        public DateTime promoPeriod { get; set; } // Changed to DateTime
    }

    public class TrasactionPeriod
    {
        // Changed to DateTime
        public DateTime startCoverageDate { get; set; }
        public DateTime endCoverageDate { get; set; }
    }

    public class Zone
    {
        public int? ZoneCode { get; set; }
        public string? ZoneName { get; set; }
    }

    public class Region
    {
        public int? RegionCode { get; set; }
        public string? RegionName { get; set; }
    }

    public class Area
    {
        public string? AreaCode { get; set; }
        public string? AreaName { get; set; }
    }

    public class Branch
    {
        public int? BranchCode { get; set; }
        public string? BranchNames { get; set; }
    }
}