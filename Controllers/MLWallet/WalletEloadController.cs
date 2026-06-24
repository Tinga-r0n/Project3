using Dapper;
using log4net;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace RaffleWebApi.Controllers.MLWallet
{
    public class WalletEloadController : Controller
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(WalletEloadController));

        [HttpPost("api/v1/Wallet/Eload/")]
        public Response WalletEload([FromBody] SelectParams selectParams)
        {
            _logger.Info($"🔵 START: WalletEload API - Promo: {selectParams.promoType}");


            string dbName = SystemConfig.Instance.Wallet_Eload_DB;
            string kpxtableWalletEload = SystemConfig.Instance.Wallet_Eload_Table;
            string dbNames = SystemConfig.Instance.WalletCKYC_Eload_DB;
            string kpxtableWalletEloadckyc = SystemConfig.Instance.WalletCKYC_Eload_Table;


            bool isPromo2 = string.Equals(selectParams.promoType, "ELOAD RETAILER PROMO", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(selectParams.serviceName, "ELOAD", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(selectParams.transactionType, "DEFAULT", StringComparison.OrdinalIgnoreCase);

            bool isPromo1 = string.Equals(selectParams.promoType, "ELOAD PROMO", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(selectParams.serviceName, "MCASH", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(selectParams.transactionType, "ELOAD", StringComparison.OrdinalIgnoreCase);


            if (!isPromo1 && !isPromo2)
            {
                _logger.Warn($"Validation Failed: Promo={selectParams.promoType}, Service={selectParams.serviceName}, Type={selectParams.transactionType}");
                return new Response
                {
                    code = 400, 
                    message = "Invalid combination of Promo Type, Service Name, and Transaction Type."
                };
            }

            if (!isPromo1 && !isPromo2)
            {
                return new Response { code = 500, message = "Invalid promo type." };
            }

            try
            {
                List<SelectedTransaction> walletRecords;
                using (var con = new MySqlConnection(Connection.Instance.WalletConnection))
                {
                    string querySQL = "";

                    if (isPromo2)
                    {
                        // ELOAD PROMO2: Specific filters for KPX and High Amount
                        querySQL = $@"
                            SELECT 
                                pt.ckyc_id, pt.reference_number AS transaction_code, pt.transaction_date,
                                pt.mobile_number, pt.address, mb.name AS branch_name, 
                                ma.name AS area_name, mr.name AS region_name, mz.name AS zone_name,
                                ROUND((pt.amount / 100000), 2) AS amount_paid
                            FROM `{dbName}`.`{kpxtableWalletEload}` pt
                                LEFT JOIN `{dbName}`.branch mb ON mb.branch_id = pt.branch_code
                                LEFT JOIN `{dbName}`.area ma ON ma.area_id = mb.area_id
                                LEFT JOIN `{dbName}`.region mr ON mr.region_id = ma.region_id
                                LEFT JOIN `{dbName}`.zone mz ON mz.zone_id = mr.zone_id
                            WHERE payment_status = 'PAID' AND app = 'KPX' AND load_status = 'POSTED'
                              AND network_name RLIKE 'SMART RETAILER'
                              AND (amount / 100000) >= 3000
                              AND transaction_date BETWEEN @Start AND @End;";
                    }
                    else
                    {
                        // ELOAD PROMO: Original implementation
                        querySQL = $@"
                            SELECT 
                                pt.ckyc_id, pt.reference_number AS transaction_code, pt.transaction_date,
                                pt.mobile_number, pt.address, mb.name AS branch_name, 
                                ma.name AS area_name, mr.name AS region_name, mz.name AS zone_name,
                                ROUND((pt.amount / 100000), 2) AS amount_paid
                            FROM `{dbName}`.`{kpxtableWalletEload}` pt
                                LEFT JOIN `{dbName}`.branch mb ON mb.branch_id = pt.branch_code
                                LEFT JOIN `{dbName}`.area ma ON ma.area_id = mb.area_id
                                LEFT JOIN `{dbName}`.region mr ON mr.region_id = ma.region_id
                                LEFT JOIN `{dbName}`.zone mz ON mz.zone_id = mr.zone_id
                            WHERE payment_status = 'PAID' AND app = 'ML MONEY' AND load_status = 'POSTED'
                              AND (load_type RLIKE 'SMART' OR network_name RLIKE 'SMART')
                              AND (amount / 100000) >= 99
                              AND transaction_date BETWEEN @Start AND @End;";
                    }

                    walletRecords = con.Query<SelectedTransaction>(querySQL, new
                    {
                        Start = $"{selectParams.transactionDate} 00:00:00",
                        End = $"{selectParams.transactionEndDate} 23:59:59"
                    }, commandTimeout: 120).ToList();
                }

                if (!walletRecords.Any())
                    return new Response { code = 404, message = "No records found for the selected criteria." };

                var finalData = new List<SelectedTransaction>();

                // --- 3. EXECUTION BRANCHING ---

                if (isPromo2)
                {
                    // PROMO2 PATH: Skip CKYC, map directly
                    foreach (var w in walletRecords)
                    {
                        w.customer_name = $"RETAILER / {w.mobile_number}";// Since CKYC is skipped
                        w.currency = "PHP";
                        w.transaction_type = "DEFAULT";
                        w.promo_type = selectParams.promoType;
                        w.service_name = "ELOAD";
                        finalData.Add(w);
                    }
                }
                else
                {
                    // PROMO1 PATH: Perform CKYC Lookup and Mobile Normalization
                    var uniqueCkycIds = walletRecords.Select(x => x.ckyc_id).Distinct().ToList();
                    Dictionary<string, dynamic> ckycLookup;

                    using (var con = new MySqlConnection(Connection.Instance.CKYCConnection))
                    {
                        string queryCKYC = $@"
                            SELECT ckyc_id, cellphone_number, 
                                   CONCAT_WS(' ', first_name, middle_name, last_name) AS customer_name
                               FROM `{dbNames}`.`{kpxtableWalletEloadckyc}`
                            WHERE ckyc_id IN @Ids AND tier_id IN (7,13);";

                        ckycLookup = con.Query<dynamic>(queryCKYC, new { Ids = uniqueCkycIds }, commandTimeout: 60)
                  .ToDictionary(
                      row => (string)row.ckyc_id.ToString(), // Explicitly cast/convert key to string
                      row => row                             // Value stays dynamic
                  );
                    }

                    foreach (var w in walletRecords)
                    {
                        if (ckycLookup.TryGetValue(w.ckyc_id.ToString(), out var c))
                        {
                            // Validate mobile matches CKYC record
                            if (NormalizeMobile(w.mobile_number) == NormalizeMobile((string)c.cellphone_number))
                            {
                                w.customer_name = c.customer_name;
                                w.currency = "PHP";
                                w.transaction_type = "ELOAD";
                                w.promo_type = selectParams.promoType;
                                w.service_name = "MCASH";
                                finalData.Add(w);
                            }
                        }
                    }
                }

                return new Response
                {
                    code = 200,
                    message = "Success",
                    data = finalData.ToArray()
                };
            }
            catch (Exception ex)
            {
                _logger.Error("API Crash:", ex);
                return new Response { code = 500, message = ex.Message };
            }
        }

        private static string NormalizeMobile(string mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile)) return string.Empty;

            return mobile.Trim()
                         .Replace(" ", "")
                         .Replace("-", "")
                         .Replace("+63", "0");
        }
    }
}