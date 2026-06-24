using IniParser.Model;
using IniParser;
using Microsoft.AspNetCore.Hosting.Server;

namespace RaffleWebApi.Helpers
{
    public class SystemConfig
    {
        private static readonly object _InstanceLock = new();
        private static SystemConfig _Credentials;
        private static readonly string Config = "C:\\kpconfig\\MLRaffleWebConfig.ini";
        private static IniData _Data = getConnectionParam(Config);
        private static readonly string domestic_server = _Data["DBConfig Domestic"]["Server"];
        private static readonly string domestic_database = _Data["DBConfig Domestic"]["Database"];
        private static readonly string domestic_user = _Data["DBConfig Domestic"]["UID"];
        private static readonly string domestic_pass = _Data["DBConfig Domestic"]["Password"];
        private static readonly string global_server = _Data["DBConfig International"]["Server"];
        private static readonly string global_database = _Data["DBConfig International"]["Database"];
        private static readonly string global_user = _Data["DBConfig International"]["UID"];
        private static readonly string global_pass = _Data["DBConfig International"]["Password"];
        private static readonly string billspay_server = _Data["DBConfig Billspayment"]["Server"];
        private static readonly string billspay_database = _Data["DBConfig Billspayment"]["Database"];
        private static readonly string billspay_user = _Data["DBConfig Billspayment"]["UID"];
        private static readonly string billspay_pass = _Data["DBConfig Billspayment"]["Password"];
        private static readonly string eload_server = _Data["DBConfig Eload"]["Server"];
        private static readonly string eload_database = _Data["DBConfig Eload"]["Database"];
        private static readonly string eload_user = _Data["DBConfig Eload"]["UID"];
        private static readonly string eload_pass = _Data["DBConfig Eload"]["Password"];
        private static readonly string bos_server = _Data["DBConfig BOS"]["Server"];
        private static readonly string bos_database = _Data["DBConfig BOS"]["Database"];
        private static readonly string bos_user = _Data["DBConfig BOS"]["UID"];
        private static readonly string bos_pass = _Data["DBConfig BOS"]["Password"];
        private static readonly string kpx_server = _Data["DBConfig kpx_domestic"]["Server"];
        private static readonly string kpx_database = _Data["DBConfig kpx_domestic"]["Database"];
        private static readonly string kpx_user = _Data["DBConfig kpx_domestic"]["UID"];
        private static readonly string kpx_pass = _Data["DBConfig kpx_domestic"]["Password"];
        private static readonly string kp_server = _Data["DBConfig kpbillpayment"]["Server"];
        private static readonly string kp_database = _Data["DBConfig kpbillpayment"]["Database"];
        private static readonly string kp_user = _Data["DBConfig kpbillpayment"]["UID"];
        private static readonly string kp_pass = _Data["DBConfig kpbillpayment"]["Password"];
        private static readonly string qcl_server = _Data["DBConfig kpx_qcl"]["Server"];
        private static readonly string qcl_database = _Data["DBConfig kpx_qcl"]["Database"];
        private static readonly string qcl_user = _Data["DBConfig kpx_qcl"]["UID"];
        private static readonly string qcl_pass = _Data["DBConfig kpx_qcl"]["Password"];
        private static readonly string wallet_server = _Data["DBConfig wallet"]["Server"];
        private static readonly string wallet_database = _Data["DBConfig wallet"]["Database"];
        private static readonly string wallet_user = _Data["DBConfig wallet"]["UID"];
        private static readonly string wallet_pass = _Data["DBConfig wallet"]["Password"];
        private static readonly string ckyc_server = _Data["DBConfig ckyc"]["Server"];
        private static readonly string ckyc_database = _Data["DBConfig ckyc"]["Database"];
        private static readonly string ckyc_user = _Data["DBConfig ckyc"]["UID"];
        private static readonly string ckyc_pass = _Data["DBConfig ckyc"]["Password"];
        private static readonly string raffle_server = _Data["DBConfig Raffle"]["Server"];
        private static readonly string raffle_database = _Data["DBConfig Raffle"]["Database"];
        private static readonly string raffle_user = _Data["DBConfig Raffle"]["UID"];
        private static readonly string raffle_pass = _Data["DBConfig Raffle"]["Password"];
        private static readonly string wallet_db = _Data["KPX Table"]["wallet_dbName"];
        private static readonly string wallet_table = _Data["KPX Table"]["kpx_table"];
        private static readonly string wallet_db_billspay = _Data["KPX Table"]["billspay_dbName"];
        private static readonly string wallet_table_billspay = _Data["KPX Table"]["billspay_tableName"];
        private static readonly string wallet_db_eload = _Data["KPX Table"]["eload_dbName"];
        private static readonly string wallet_db_eloadckyc = _Data["KPX Table"]["ckyc_dbName"];
        private static readonly string wallet_table_eload = _Data["KPX Table"]["eload_tableName"];
        private static readonly string wallet_table_eloadckyc = _Data["KPX Table"]["ckyc_tableName"];
        private static readonly string wallet_db_gcash = _Data["KPX Table"]["gcash_dbName"];
        private static readonly string wallet_table_gcash = _Data["KPX Table"]["gcash_tableName"];
        private static readonly string wallet_db_qrph = _Data["KPX Table"]["qrph_send_dbName"];
        private static readonly string wallet_table_qrph = _Data["KPX Table"]["qrph_send_kpxTable"];
        private static readonly string wallet_table_GTU = _Data["KPX Table"]["wallet_GTU"];
        private static readonly string loans_server = _Data["DBConfig Loans"]["Server"];
        private static readonly string loans_database = _Data["DBConfig Loans"]["Database"];
        private static readonly string loans_user = _Data["DBConfig Loans"]["UID"];
        private static readonly string loans_pass = _Data["DBConfig Loans"]["Password"];
        private static readonly string forex_server = _Data["DBConfig Forex"]["Server"];
        private static readonly string forex_database = _Data["DBConfig Forex"]["Database"];
        private static readonly string forex_user = _Data["DBConfig Forex"]["UID"];
        private static readonly string forex_pass = _Data["DBConfig Forex"]["Password"];
        private static readonly string kpglobal_server = _Data["DBConfig kpglobal"]["Server"];
        private static readonly string kpglobal_database = _Data["DBConfig kpglobal"]["Database"];
        private static readonly string kpglobal_user = _Data["DBConfig kpglobal"]["UID"];
        private static readonly string kpglobal_pass = _Data["DBConfig kpglobal"]["Password"];
        public static IniData getConnectionParam(string _path)
        {
            FileIniDataParser fileReader = new FileIniDataParser();
            IniData data = fileReader.ReadFile(_path);

            return data;
        }

        private readonly string _QclConnection = $"server={qcl_server};" +
                                      $"database={qcl_database};" +
                                      $"port=3306;" +
                                      $"username={qcl_user};" +
                                      $"Password={qcl_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _RaffleConnection = $"server={raffle_server};" +
                                      $"database={raffle_database};" +
                                      $"port=3306;" +
                                      $"username={raffle_user};" +
                                      $"Password={raffle_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _DomesticConnection = $"server={domestic_server};" +
                                      $"database={domestic_database};" +
                                      $"port=3306;" +
                                      $"username={domestic_user};" +
                                      $"Password={domestic_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _GlobalConnection = $"server={global_server};" +
                                      $"database={global_database};" +
                                      $"port=3306;" +
                                      $"username={global_user};" +
                                      $"Password={global_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _BillsPayConnection = $"server={billspay_server};" +
                                      $"database={billspay_database};" +
                                      $"port=3306;" +
                                      $"username={billspay_user};" +
                                      $"Password={billspay_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _EloadConnection = $"server={eload_server};" +
                                      $"database={eload_database};" +
                                      $"port=3306;" +
                                      $"username={eload_user};" +
                                      $"Password={eload_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _BOSConnection = $"server={bos_server};" +
                                      $"database={bos_database};" +
                                      $"port=3306;" +
                                      $"username={bos_user};" +
                                      $"Password={bos_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _KPXConnection = $"server={kpx_server};" +
                                      $"database={kpx_database};" +
                                      $"port=3306;" +
                                      $"username={kpx_user};" +
                                      $"Password={kpx_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _KPConnection = $"server={kp_server};" +
                                      $"database={kp_database};" +
                                      $"port=3306;" +
                                      $"username={kp_user};" +
                                      $"Password={kp_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _WalletConnection = $"server={wallet_server};" +
                                      $"database={wallet_database};" +
                                      $"port=3306;" +
                                      $"username={wallet_user};" +
                                      $"Password={wallet_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";


        private readonly string _CKYCConnection = $"server={ckyc_server};" +
                                      $"database={ckyc_database};" +
                                      $"port=3306;" +
                                      $"username={ckyc_user};" +
                                      $"Password={ckyc_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _LoansConnection = $"server={loans_server};" +
                                      $"database={loans_database};" +
                                      $"port=3306;" +
                                      $"username={loans_user};" +
                                      $"Password={loans_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _ForexConnection = $"server={forex_server};" +
                                      $"database={forex_database};" +
                                      $"port=3306;" +
                                      $"username={forex_user};" +
                                      $"Password={forex_pass};" +
                                      $"pooling=true;" +
                                      $"min pool size=0;" +
                                      $"max pool size=200;" +
                                      $"connection lifetime=0; connection timeout = 60;" +
                                      $"Convert Zero Datetime = True;";

        private readonly string _KpglobalConnection = $"server={kpglobal_server};" +
                                     $"database={kpglobal_database};" +
                                     $"port=3306;" +
                                     $"username={kpglobal_user};" +
                                     $"Password={kpglobal_pass};" +
                                     $"pooling=true;" +
                                     $"min pool size=0;" +
                                     $"max pool size=200;" +
                                     $"connection lifetime=0; connection timeout = 60;" +
                                     $"Convert Zero Datetime = True;";

        public string QCLCon => _QclConnection;
        public string RaffleCon => _RaffleConnection;
        public string DomesticCon => _DomesticConnection;
        public string GlobalCon => _GlobalConnection;
        public string BillsCon => _BillsPayConnection;
        public string EloadCon => _EloadConnection;
        public string BosCon => _BOSConnection;
        public string KPXCon => _KPXConnection;
        public string KPCon => _KPConnection;
        public string WalletCon => _WalletConnection;
        public string CKYCCon => _CKYCConnection;
        public string LoansCon => _LoansConnection;
        public string ForexCon => _ForexConnection;
        public string KpglobalCon => _KpglobalConnection;
        public string Wallet_db => wallet_db;
        public string Wallet_table => wallet_table;
        public string Wallet_BillsPay_DB => wallet_db_billspay;
        public string Wallet_BillsPay_Table => wallet_table_billspay;
        public string Wallet_Eload_DB => wallet_db_eload;
        public string WalletCKYC_Eload_DB => wallet_db_eloadckyc;
        public string Wallet_Eload_Table => wallet_table_eload;
        public string WalletCKYC_Eload_Table => wallet_table_eloadckyc;
        public string Wallet_Gcash_Db => wallet_db_gcash;
        public string Wallet_Gcash_Table => wallet_table_gcash;
        public string Wallet_QRPH_DB => wallet_db_qrph;
        public string Wallet_QRPH_Table => wallet_table_qrph;
        public string Wallet_GTU_Table => wallet_table_GTU;
        public static SystemConfig Instance
        {
            get
            {
                if (_Credentials == null)
                {
                    lock (_InstanceLock)
                    {
                        if (_Credentials == null)
                        {
                            _Credentials = new SystemConfig();
                        }
                    }
                }
                return _Credentials;
            }
        }

        public string getFields(string Path, string Key, string Value)
        {
            var ini = new INIFile(Path);
            return ini.IniReadValue(Key, Value);
        }
    }
}
