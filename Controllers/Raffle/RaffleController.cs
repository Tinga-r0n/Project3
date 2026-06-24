using Dapper;
using log4net;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;

namespace RaffleWebApi.Controllers.Milyonaryo
{
    public class RaffleController : Controller
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(RaffleController));
        [HttpPost("api/v1/Raffle/")]
        public Response Raffle([FromBody] SelectParams selectParams, List<int> serviceIds)
        {
            _logger.Info("Start process in MilyonaryoPayout.");
            string dbName = Connection.Instance.WesternUnion_DB;
            string kpxtableWU = Connection.Instance.kpxtableWU;
            string raffle = Connection.Instance.dbName;

            DateTime dateTime = Convert.ToDateTime(selectParams.transactionDate);
            DateTime enddateTime = Convert.ToDateTime(selectParams.transactionEndDate);

            // For example: Start of day (00:00:00) and End of day (23:59:59)
            DateTime finalStart = dateTime.Date;
            DateTime finalEnd = enddateTime.Date.AddDays(1).AddTicks(-1);
            string Query = string.Empty;
            //string promoCoverage = selectParams.promoType;
            string[] types = selectParams.transactionType?.Split(',')
               .Select(t => t.Trim().ToUpper())
               .ToArray() ?? Array.Empty<string>();
            string[] promoCoverage = selectParams.promoType?.Split(',')
                      .Select(t => t.Trim().ToUpper())
                      .ToArray() ?? Array.Empty<string>();
            int serviceId = selectParams.serviceId;
            int? partnerId = null;
            string[] serviceNames = selectParams.serviceName?
              .Split(',', StringSplitOptions.RemoveEmptyEntries)
              .Select(s => s.Trim())
              .ToArray()
              ?? Array.Empty<string>();
            _logger.Info("Startingg...");

            if (serviceIds == null || serviceIds.Count == 0)
            {
                return new Response { code = 400, message = "No serviceIds supplied for Milyonaryo.", data = null };
            }

            var allTransactions = new List<SelectedTransaction>();
            var seenTransactionCodes = new HashSet<string>();

            try
            {
                // 🔹 Step 1: Get Partner ID and Service Name
                using (var con = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    con.Open();




                        _logger.Info("If national or not...");

                        var parameters = new DynamicParameters();

                    var serviceNamesArray = selectParams.serviceName; 

                    parameters.Add("p_service_names", (serviceNamesArray != null && serviceNamesArray.Any())
                        ? string.Join(",", serviceNamesArray)
                        : null);


                    parameters.Add("p_promo_types", (selectParams.promoType?.Any() == true)
                        ? string.Join(",", selectParams.promoType)
                        : null);

                    parameters.Add("p_transaction_types", (selectParams.transactionType != null && selectParams.transactionType.Any())
                        ? string.Join(",", selectParams.transactionType)
                        : null);

                    parameters.Add("p_start_date", finalStart);
                    parameters.Add("p_end_date", finalEnd);
                    parameters.Add("p_is_national", selectParams.isNational);

                    parameters.Add("p_zone_id",
           (selectParams.isNational == 1) ? null :
           (selectParams.ZoneCode?.Any() == true ? string.Join(",", selectParams.ZoneCode) : null));

                    // 2. Region names
                    parameters.Add("p_region_names", (selectParams.isNational == 1) ? null :
                        (selectParams.RegionName?.Any() == true ? string.Join(",", selectParams.RegionName) : null));

                    // 3. Area names
                    parameters.Add("p_area_names", (selectParams.isNational == 1) ? null :
                        (selectParams.AreaName?.Any() == true ? string.Join(",", selectParams.AreaName) : null));

                    // 4. Branch names
                    parameters.Add("p_branch_names", (selectParams.isNational == 1) ? null :
                        (selectParams.BranchName?.Any() == true ? string.Join(",", selectParams.BranchName) : null));



                    var result = con.Query<dynamic>(
                            Queries.Instance.get_transactions,
                            parameters,
                            commandType: CommandType.StoredProcedure
                        ).ToList();

                        if (result == null || result.Count == 0)
                        {
                            _logger.Info($"Milyonaryo: no transactions for service '{serviceNames}' .");
                          
                        }

                        foreach (var transaction in result)
                        {
                            string code = Convert.ToString(transaction.transaction_code);
                            if (string.IsNullOrWhiteSpace(code)) continue;
                            if (seenTransactionCodes.Contains(code)) continue; // dedupe across services

                            seenTransactionCodes.Add(code);

                            decimal amountPaid = 0M;
                            decimal customerCharge = 0M;
                            decimal.TryParse(Convert.ToString(transaction.amount_paid), NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out amountPaid);
                            decimal.TryParse(Convert.ToString(transaction.customer_charge), NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out customerCharge);

                            allTransactions.Add(new SelectedTransaction
                            {
                                transaction_code = code,
                                transaction_date = Convert.ToDateTime(transaction.transaction_date),
                                currency = transaction.currency,
                                service_name = transaction.service_name,
                                promo_type = transaction.promo_type,
                                transaction_type = transaction.transaction_type,
                                amount_paid = amountPaid,
                                customer_charge = customerCharge,
                                customer_name = transaction.customer_name,
                                address = transaction.address,
                                mobile_number = transaction.mobile_number,
                                branch_name = transaction.branch_name,
                                region_name = transaction.region_name,
                                area_name = transaction.area_name,
                                zone_name = transaction.zone_name
                            });
                        }
                     // foreach serviceId

                    // using conn

                    return new Response
                    {
                        code = allTransactions.Any() ? 200 : 404,
                        message = allTransactions.Any() ? "Success" : "No transactions found for provided Milyonaryo service IDs",
                        data = allTransactions,
                        service_id = 0,
                        system_type = "MILYONARYO"
                    };
                }
            }

            catch (Exception ex)
            {
                _logger.Error("Unhandled error in Milyonaryo batch method", ex);
                return new Response
                {
                    code = 500,
                    message = ex.Message,
                    data = ex.ToString()
                };
            }
        }
    }
}

