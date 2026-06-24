using System.Xml.Linq;

namespace RaffleWebApi.Helpers
{
    public class Queries
    {
        private static readonly object _InstanceLock = new();
        private static Queries _Queries;
        private static string dbName = Connection.Instance.DBName;
        private static string WesternUnDB = Connection.Instance.WesternUnion_DB;
        public static Queries Instance
        {
            get
            {
                if (_Queries == null)
                {
                    lock (_InstanceLock)
                    {
                        if (_Queries == null)
                        {
                            _Queries = new Queries();
                        }
                    }
                }
                return _Queries;
            }
        }
        
        //QCL
        public string get_zone_from_qcl_kpx = "SELECT `kpx_zone_id` AS zonecode,`name` As zonename FROM ml_jewellers_sequelize.zones";
        public string get_region_from_qcl_kpx = "SELECT `name` AS regionname, `kpx_region_id` AS  regioncode FROM ml_jewellers_sequelize.regions WHERE kpx_zone_id IN  @zonecodes;";
        public string get_area_from_qcl_kpx = "SELECT `kpx_area_id` AS areacode, `name` AS areaname FROM `ml_jewellers_sequelize`.areas WHERE kpx_region_id IN @regioncodes ;";
        public string get_branch_from_qcl_kpx = "SELECT `kpx_branch_id` AS branchcode, `branch_name` AS branchname FROM `ml_jewellers_sequelize`.branches WHERE kpx_area_id IN @areacodes;";

        //BILLSPAY
        public string get_region_from_billspayment = "SELECT regionname,regioncode FROM `kpusers`.`region` WHERE zonecode IN @zonecodes;";
        public string get_area_from_billspayment = "SELECT areacode, areaname FROM `kpusers`.`area` WHERE regioncode = @regioncodes AND zonecode IN @zonecodes";
        public string get_zone_from_billspayment = "SELECT zonecode,zonename FROM `kpusers`.`zonecodes`;";
        public string get_branch_from_billspayment = "SELECT branchcode, branchname FROM `kpusers`.`branches` WHERE areacode IN areacodes AND regioncode IN @regioncodes AND zonecode IN @zonecodes";

        //GLOBAL
        public string get_zone_from_international = "SELECT zonecode,zonename FROM `kpusersglobal`.`zonecodes`;";
        public string get_area_from_international = "SELECT areacode, areaname FROM `kpusersglobal`.`area` WHERE regioncode IN @regioncodes AND zonecode IN @zonecodes";
        public string get_region_from_international = "SELECT regionname,regioncode FROM `kpusersglobal`.`region` WHERE zonecode IN @zonecodes;";
        public string get_branch_from_international = "SELECT branchname,branchcode FROM `kpusersglobal`.`branches` WHERE areacode IN areacodes AND regioncode IN @regioncodes AND zonecode IN @zonecodes";

        //KP7
        public string get_zone_from_domestic_kp7 = "SELECT zonecode,zonename FROM `kpusers`.`zonecodes`;";
        public string get_region_from_domestic_kp7 = "SELECT regioncode,regionname FROM `kpusers`.`region` WHERE zonecode IN @zonecodes;";
        public string get_area_from_domestic_kp7 = "SELECT areacode, areaname FROM `kpusers`.`area` WHERE regioncode IN @regioncodes AND zonecode IN @zonecodes";
        public string get_branch_from_domestic_kp7 = "SELECT branchcode, branchname FROM `kpusers`.`branches` WHERE  areacode IN @areacodes AND regioncode IN @regioncodes AND zonecode IN @zonecodes";

        //KPX
        public string get_zone_from_kpx = $"SELECT `zone_id` AS zonecode,`name` AS zonename FROM {dbName}.`zone`;";
        public string get_area_from_kpx = $"SELECT area_id AS areacode, `name` AS areaname FROM {dbName}.area WHERE region_id IN @regioncodes;";
        public string get_region_from_kpx = $"SELECT `name` AS regionname, region_id AS regioncode FROM {dbName}.region WHERE zone_id IN @zonecodes;";

        public string get_branch_from_kpx = $"SELECT branch_id AS branchcode, `name` AS branchname FROM {dbName}.branch WHERE  area_id IN @areacodes;";

        //Loans
        public string get_zone_from_loans = $"SELECT `zone_id` AS zonecode,`name` AS zonename FROM mlloansdb.`zone`;";
        public string get_area_from_loans = $"SELECT area_id AS areacode, `name` AS areaname FROM mlloansdb.area WHERE region_id IN @regioncodes;";
        public string get_region_from_loans = $"SELECT `name` AS regionname, region_id AS regioncode FROM mlloansdb.region WHERE zone_id IN @zonecodes;";

        public string get_branch_from_loans = $"SELECT branch_id AS branchcode, `name` AS branchname FROM mlloansdb.branch WHERE  area_id IN @areacodes;";
        //Western Union
        public string get_zone_for_western = $"SELECT `zone_id` AS zonecode,`name` AS zonename FROM {WesternUnDB}.`zone`;";
        public string get_area_for_western = $"SELECT area_id AS areacode, `name` AS areaname FROM {WesternUnDB}.area WHERE region_id = @regioncode;";
        public string get_region_for_western = $"SELECT `name` AS regionname, region_id AS  regioncode FROM {WesternUnDB}.region WHERE zone_id = @zonecode;";

        //RAFFLE
        public string generate_control_number = "SELECT * FROM `ml_raffle`.`generate_control_number`";
        public string get_draws_by_user = "generate_draws";
        public string get_entry = "select_entry";
        public string select_no_draw = "available_draws";
        public string insert_winners = "insert_winners";
        public string draw_hisotry = "draw_history";
        public string draw_entries = "draw_entries";
        public string draw_winners = "draw_winners";
        public string update_entry = "update_entry";
        public string update_prize = "update_prize";
        public string select_draw_id_using_prizeID = "SELECT draw_id FROM `ml_raffle`.`prizes` WHERE prize_id = @prizeID;";
        public string update_no_of_draws = "update_no_of_draws";
        public string get_remaining_entries = "select_remianing_entries";
        public string get_entries = "get_entries";
        public string insert_pick_settings = "insert_pick_settings";
        public string check_limit_of_draws = "check_limit_of_entries";
        public string insert_user = "insert_user";
        public string get_user_details = "get_user_details";
        public string insert_draws = "insert_draw";
        public string insert_entries = "insert_entries_json";
        public string get_draw_id = "get_draw_id";
        public string get_services_and_transTypes = "SELECT * FROM `ml_raffle`.`get_services_and_types`;";
        public string get_partner = "get_partner_id";
        public string insert_raffleEntry = "insert_raffle_entry";
        public string insert_milyonaryo_Entry = "insert_milyonaryo_entry";
        public string insert_promo_criteria = "insert_promo_upload";
        public string get_promo_criteria = "get_all_promo_uploads";
        public string get_transactions = "get_transactions";
        public string update_draw_state = "update_draw_state";
        public string update_prize_no_of_draws = "update_prize_no_of_draws";
        public string get_draw_counts = "get_draw_count";
    }
}
