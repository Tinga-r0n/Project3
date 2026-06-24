using Dapper;
using log4net;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using System;
using System.Linq;

namespace RaffleWebApi.Controllers.CronJob
{
    public class SyncService
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(SyncService));

        public class Zone
        {
            public int zone_id { get; set; }
            public string name { get; set; }
        }

        public class Region
        {
            public int region_id { get; set; }
            public int? zone_id { get; set; }
            public string name { get; set; }

        }

        public class Area
        {
            public int area_id { get; set; }
            public int? region_id { get; set; }
            public string name { get; set; }

        }

        public class Branch
        {
            public int branch_id { get; set; }
            public int? area_id { get; set; }
            public string name { get; set; }

        }

        public class Service
        {
            public int service_id { get; set; }
            public string service_name { get; set; }
            public int? partner_id { get; set; }
        }

        public class Partner
        {
            public int partner_id { get; set; }
            public string name { get; set; }
        }

        public void SyncAll()
        {
            try { SyncZones(); _logger.Info("Zones synced successfully."); }
            catch (Exception ex) { _logger.Error("Error syncing Zones", ex); }

            try { SyncRegions(); _logger.Info("Regions synced successfully."); }
            catch (Exception ex) { _logger.Error("Error syncing Regions", ex); }

            try { SyncAreas(); _logger.Info("Areas synced successfully."); }
            catch (Exception ex) { _logger.Error("Error syncing Areas", ex); }

            try { SyncBranches(); _logger.Info("Branches synced successfully."); }
            catch (Exception ex) { _logger.Error("Error syncing Branches", ex); }

            //try { SyncServicePartners(); _logger.Info("Service partners synced successfully."); }
            //catch (Exception ex) { _logger.Error("Error syncing Service Partners", ex); }
        }

        private void SyncZones()
        {
            using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
            using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);

            var zones = kpxCon.Query<Zone>("SELECT zone_id, name FROM zone");

            foreach (var z in zones)
            {
                raffleCon.Execute(@"
                    INSERT INTO zones (zone_id, name)
                    VALUES (@zone_id, @name)
                    ON DUPLICATE KEY UPDATE name = @name", z);
            }
        }

        private void SyncRegions()
        {
            using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
            using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);

            var regions = kpxCon.Query<Region>("SELECT region_id, zone_id, name FROM region");

            foreach (var r in regions)
            {
                raffleCon.Execute(@"
                    INSERT INTO regions (region_id, zone_id, name)
                    VALUES (@region_id, @zone_id, @name)
                    ON DUPLICATE KEY UPDATE zone_id = @zone_id, name = @name ", r);
            }
        }

        private void SyncAreas()
        {
            using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
            using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);

            var areas = kpxCon.Query<Area>("SELECT area_id, region_id, name FROM area");

            foreach (var a in areas)
            {
                raffleCon.Execute(@"
                    INSERT INTO areas (area_id, region_id, name)
                    VALUES (@area_id, @region_id, @name)
                    ON DUPLICATE KEY UPDATE region_id = @region_id, name = @name", a);
            }
        }

        private void SyncBranches()
        {
            using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
            using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);

            var branches = kpxCon.Query<Branch>("SELECT branch_id, area_id, name FROM branch");

            foreach (var b in branches)
            {
                raffleCon.Execute(@"
                    INSERT INTO branch (branch_id, area_id, name)
                    VALUES (@branch_id, @area_id, @name)
                    ON DUPLICATE KEY UPDATE area_id = @area_id, name = @name", b);
            }
        }

    }
}
