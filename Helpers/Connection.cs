using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace RaffleWebApi.Helpers
{
    public class Connection
    {
        private static readonly object _InstanceLock = new();
        private static Connection _Credentials;
        private static readonly string Config = "C:\\kpconfig\\MLRaffleWebConfig.ini";

        public readonly string RaffleConnection = SystemConfig.Instance.RaffleCon;
        public readonly string DomesticConnection = SystemConfig.Instance.DomesticCon;
        public readonly string GlobalConnection = SystemConfig.Instance.GlobalCon;
        public readonly string BillsPayConnection = SystemConfig.Instance.BillsCon;
        public readonly string EloadConnection = SystemConfig.Instance.EloadCon;
        public readonly string BOSConnection = SystemConfig.Instance.BosCon;
        public readonly string KPXConnection = SystemConfig.Instance.KPXCon;
        public readonly string KPConnection = SystemConfig.Instance.KPCon;
        public readonly string QCLConnection = SystemConfig.Instance.QCLCon;
        public readonly string WalletConnection = SystemConfig.Instance.WalletCon;
        public readonly string CKYCConnection = SystemConfig.Instance.CKYCCon;
        public readonly string LoansConnection = SystemConfig.Instance.LoansCon;
        public readonly string ForexConnection = SystemConfig.Instance.ForexCon;
        public readonly string KpglobalConnection = SystemConfig.Instance.KpglobalCon;
        public string admin_user = SystemConfig.Instance.getFields(Config, "Raffle Admin", "user");
        public string admin_pass = SystemConfig.Instance.getFields(Config, "Raffle Admin", "pass");
        public string endpoint = SystemConfig.Instance.getFields(Config, "BaseAddress", "endpoint");
        public string threshold = SystemConfig.Instance.getFields(Config, "Threshold", "count");
        public string DBName = SystemConfig.Instance.getFields(Config, "KPX Table", "dbName");
        public string dbName = SystemConfig.Instance.getFields(Config, "Raffle Table", "dbRaffleName");
        public string kpxtable = SystemConfig.Instance.getFields(Config, "KPX Table", "kpxtable");
        public string WesternUnion_DB = SystemConfig.Instance.getFields(Config, "KPX Table", "westernunionDB");
        public string loansDB = SystemConfig.Instance.getFields(Config, "LOANS Table", "loansDB");
        public string kpxtableWU = SystemConfig.Instance.getFields(Config, "KPX Table", "kpxtableWU");
        public string walletDatabase = SystemConfig.Instance.getFields(Config, "KPX Table", "kpxtableWU");
        public string wallet_bills_pay = SystemConfig.Instance.getFields(Config, "","");
        public static Connection Instance
        {
            get
            {
                if (_Credentials == null)
                {
                    lock (_InstanceLock)
                    {
                        if (_Credentials == null)
                        {
                            _Credentials = new Connection();
                        }
                    }
                }
                return _Credentials;
            }
        }
    }
}
