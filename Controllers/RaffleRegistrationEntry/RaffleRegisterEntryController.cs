using Dapper;
using log4net;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;

namespace RaffleWebApi.Controllers.RaffleRegistrationEntry
{
    [ApiController]
    public class RaffleRegisterEntryController : ControllerBase
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(RaffleRegisterEntryController));
        private readonly IConfiguration _config;

        string kpxtableWU = Connection.Instance.kpxtableWU;
        string dbName = Connection.Instance.WesternUnion_DB;

        public RaffleRegisterEntryController(IConfiguration config)
        {
            _config = config;
        }

        [HttpPost("api/v1/RegisterEntry")]
        public IActionResult Index([FromBody] raffleEntry customer)
        {
            _logger.Info("Starting RegisterEntry process...");

            var type = customer.transaction_type?.ToUpper();
            _logger.Info($"Transaction type received: {type}");

            if (type != "SENDOUT" && type != "PAYOUT")
            {
                _logger.Warn($"Invalid transaction type: {type}");
                return Ok(new Response
                {
                    code = 400,
                    message = "Invalid transaction type. Allowed values: SENDOUT or PAYOUT.",
                    data = null
                });
            }

            using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
            using (var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection))
            {
                raffleCon.Open();
                kpxCon.Open();
                _logger.Info("Database connections opened.");

                using var transaction = raffleCon.BeginTransaction(IsolationLevel.ReadCommitted);

                try
                {
                    _logger.Info("Checking if reference number exists in KPX DB...");

                    var checkReferenceQuery = $@"
                                           SELECT 
                                  pt.contact_number AS contactNo,
                                  pt.currency AS currency,
                                  ROUND((pt.principal_amount / 100000), 2) AS principalAmount,
                                  pt.partner_id AS partnerId,
                                  pt.branch_id AS branch_id,
                                  pn.name AS partnerName,
                                  COALESCE( NULLIF(pt.sender_full_name, ''), 
                                  CONCAT_WS(' ', pt.sender_first_name, pt.sender_middle_name, pt.sender_last_name)
                                    ) AS sender_full_name,
                                    CONCAT_WS(' ', pt.receiver_first_name, pt.receiver_middle_name, pt.receiver_last_name) AS receiver_full_name
                                  FROM {dbName}.{kpxtableWU} pt
                        LEFT JOIN {dbName}.partner p ON p.partner_id = pt.partner_id
                        LEFT JOIN {dbName}.`branch` mb ON mb.branch_id = pt.branch_id
                        LEFT JOIN {dbName}.`area` ma ON ma.area_id = mb.area_id
                        LEFT JOIN {dbName}.`region` mr ON mr.region_id = ma.region_id
                        LEFT JOIN {dbName}.`zone` mz ON mz.zone_id = mr.zone_id
                        LEFT JOIN {dbName}.partner pn ON pn.partner_id = pt.partner_id
                                WHERE pt.partner_reference_number = @ReferenceNo
                                  AND p.name = @PartnerName
                                  AND pt.type = @TransactionType
                                  AND (
                                       (@TransactionType = 'SENDOUT'
                                        AND pt.status = 'SENT'
                                        AND pt.sent_date >= DATE(@TransactionDate)
                                        AND pt.sent_date <  DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                       )
                                    OR (@TransactionType = 'PAYOUT'
                                        AND pt.status = 'CLAIMED'
                                      AND pt.claimed_date >=  DATE(@TransactionDate)
                                      AND pt.claimed_date <  DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                       )
                                  )
                                LIMIT 1;

                    ";

                    var fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(checkReferenceQuery, new
                     {
                        ReferenceNo = customer.reference_no?.Trim(),
                        PartnerName = customer.service_name?.Trim(),
                        TransactionType = customer.transaction_type.ToUpper(),
                        TransactionDate = customer.transaction_date
                      });

                    if (fetchedInfo == null)
                       {
                        _logger.Warn($"Reference number '{customer.reference_no}' not found in KPX system.");
                        return Ok(new Response
                        {
                            code = 404,
                            message = $"Reference number '{customer.reference_no}' not found in KPX system.",
                            data = null
                        });
                    }


                    // Check only if partner is WESTERN UNION
                    //string partner = (fetchedInfo.partnerName ?? "").Trim().ToUpper();
                    //if (partner == "WESTERN UNION" || partner == "MONEYGRAM")

                    // {
                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;

                    // _logger.Info("Connecting to forex database...");

                    //using (var forexCon = new MySqlConnection(Connection.Instance.ForexConnection))
                    //{
                    //    try
                    //    {
                    //        // Parse connection string to log safe details
                    //        var builder = new MySqlConnectionStringBuilder(Connection.Instance.ForexConnection);
                    //        _logger.Info($"Forex DB Host: {builder.Server}, Database: {builder.Database}");

                    //        forexCon.Open();
                    //        _logger.Info("Successfully connected to forex database.");

                    //        decimal phpToUsdRate = forexCon.QueryFirstOrDefault<decimal?>(@"
                    //                SELECT ROUND(rate, 2) AS rate
                    //                FROM ml_forex.globalratelogs
                    //                WHERE currency = 'USD'
                    //                  AND remarks LIKE '%Overriden%'
                    //                ORDER BY systemcreated DESC
                    //                LIMIT 1;
                    //            ") ?? 0;

                    //        _logger.Info($"Fetched overridden USD rate: {phpToUsdRate}");

                    //        if (phpToUsdRate <= 0)
                    //        {
                    //            _logger.Error("No valid overridden USD rate found in mlforexrate.");
                    //            return Ok(new Response
                    //            {
                    //                code = 500,
                    //                message = "Exchange rate not available. Please try again later.",
                    //                data = null
                    //            });
                    //        }

                    //        decimal amountInUsd = dbCurrency switch
                    //        {
                    //            "USD" => dbAmount,
                    //            "PHP" => dbAmount / phpToUsdRate,
                    //            _ => -1
                    //        };

                    //        if (amountInUsd < 0)
                    //        {
                    //            _logger.Warn($"Unsupported currency '{dbCurrency}' for reference '{customer.reference_no}'.");
                    //            return Ok(new Response
                    //            {
                    //                code = 400,
                    //                message = $"Unsupported currency '{dbCurrency}'. Only USD and PHP are supported.",
                    //                data = null
                    //            });
                    //        }

                    if (customer.amount != dbAmount)
                                {
                                    _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. Entered: {customer.amount}, Expected: {dbAmount} {dbCurrency}");
                                    return Ok(new Response
                                    {
                                        code = 400,
                                        message = $"The entered amount does not match our records.",
                                        data = null
                                    });
                                }

                                //if (partner == "WESTERN UNION" && amountInUsd < 100)
                                //{
                                //    _logger.Warn($"Amount too low for reference '{customer.reference_no}'. Entered: {dbAmount} {dbCurrency} (~{amountInUsd:F2} USD)");
                                //    return Ok(new Response
                                //    {
                                //        code = 400,
                                //        message = "Amount must not be less than 100 USD equivalent.",
                                //        data = null
                                //    });
                                //}
                           // }
                    //        catch (Exception ex)
                    //        {
                    //            _logger.Error("Error occurred while connecting to forex database.", ex);
                    //            throw; // rethrow so upper try/catch handles it
                    //        }
                    //    }

                    //}

                    // Common validation for SENDOUT/PAYOUT
                    if (type == "SENDOUT" || type == "PAYOUT")
                    {
                        // Decide whose name to validate based on transaction type
                        string dbFullName = type.Equals("SENDOUT", StringComparison.OrdinalIgnoreCase)
                            ? fetchedInfo.sender_full_name
                            : fetchedInfo.receiver_full_name;

                        string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                        string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                        // --- NAME VALIDATION ---
                        if (!IsNameMatch(dbFullName ?? "", customer.full_name ?? ""))
                        {
                            string whoToProvide = type.Equals("PAYOUT", StringComparison.OrdinalIgnoreCase) ? "receiver" : "sender";

                            _logger.Warn(
                                $"Customer name mismatch for reference '{customer.reference_no}'. " +
                                $"DB Name: '{dbFullName}', Req Name: '{customer.full_name}'"
                            );

                            return Ok(new Response
                            {
                                code = 400,
                                message = $"The provided {whoToProvide} name does not match our transaction record. " +
                                          $"Please double-check and try again.",
                                data = null
                            });
                        }

                        // --- CONTACT VALIDATION ---
                        if (!string.Equals(dbContactTrimmed, reqContactTrimmed, StringComparison.OrdinalIgnoreCase))
                        {
                            string whoToProvide = type.Equals("PAYOUT", StringComparison.OrdinalIgnoreCase) ? "receiver" : "sender";

                            _logger.Warn(
                                $"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                $"DB Contact: '{dbContactTrimmed}', Req Contact: '{reqContactTrimmed}'"
                            );

                            return Ok(new Response
                            {
                                code = 400,
                                message = $"The provided {whoToProvide} contact number does not match our records. " +
                                          $"Please verify and try again.",
                                data = null
                            });
                        }
                    }


                    // Insert raffle entry
                    _logger.Info("Reference found in KPX DB, preparing insert...");

                    string Cunrrency = fetchedInfo.currency;
                    uint BranchID = fetchedInfo.branch_id;

                    var result = raffleCon.Execute(
                        Queries.Instance.insert_raffleEntry,
                        new
                        {
                            fullName = customer.full_name.ToUpper(),
                            referenceNo = customer.reference_no,
                            transactionType = customer.transaction_type,
                            serviceName = customer.service_name,
                            Address = customer.address,
                            Amount = customer.amount,
                            contactNo = customer.contact_no,
                            transactionDate = customer.transaction_date,
                            Currency = Cunrrency,
                            Policy = customer.policy,
                            BranchId = BranchID,
                            PromoType = customer.promo_type
                        },
                        transaction, 180, CommandType.StoredProcedure
                    );

                    _logger.Info($"Insert result: {result}");
                    if (result != 1)
                    {
                        _logger.Error("Insert failed, rolling back transaction.");
                        transaction.Rollback();
                        return Ok(new Response { code = 400, message = "Insert failed.", data = null });
                    }

                    transaction.Commit();
                    _logger.Info("Transaction committed successfully.");
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result.ToString() });
                   }
                   catch (MySqlException ex) when (ex.Number == 1062)
                   {
                    _logger.Warn($"Duplicate reference number attempted: {customer.reference_no}");
                    transaction.Rollback();

                    return Ok(new Response
                    {
                        code = 409,
                        message = $"Reference number '{customer.reference_no}' already exists.",
                        data = null
                    });
                   }
                  catch (Exception ex)
                   {
                    _logger.Error("Unhandled error during RegisterEntry process.", ex);
                    transaction.Rollback();

                    return Ok(new Response
                    {
                        code = 500,
                        message = "An unexpected error occurred.",
                        data = ex.ToString()
                    });
                }
            }
        }


        private bool IsNameMatch(string dbName, string inputName)
        {
            if (string.IsNullOrWhiteSpace(dbName) || string.IsNullOrWhiteSpace(inputName))
                return false;

            // Normalize both names: uppercase, remove dots, trim spaces
            string Normalize(string s) =>
                string.Join(" ", s.ToUpper()
                                  .Replace(".", "")
                                  .Split(' ', StringSplitOptions.RemoveEmptyEntries));

            var dbParts = Normalize(dbName).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var inputParts = Normalize(inputName).Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Must have at least 2 parts in input (first + last)
            if (inputParts.Length < 2)
                return false;

            // Get required parts from DB (first and last)
            string dbFirst = dbParts.First();
            string dbLast = dbParts.Last();

            // Must contain both exact matches (order-insensitive)
            bool hasFirst = inputParts.Contains(dbFirst);
            bool hasLast = inputParts.Contains(dbLast);

            // Ensure no part in input is misspelled or extra
            bool allPartsValid = inputParts.All(p => dbParts.Contains(p));

            // Must match first and last, and all input parts must exist in DB
            return hasFirst && hasLast && allPartsValid;
        }


        [HttpGet("AllRegistered")]
        public async Task<IActionResult> GetAllRegistrations(
            [FromQuery] string? startDate = null,
            [FromQuery] string? endDate = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            [FromQuery] string promoType = "ALL")
        {
            int currentPage = page < 1 ? 1 : page;
            int limit = pageSize < 1 ? 50 : pageSize;
            int offset = (currentPage - 1) * limit;

            try
            {
                using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    var filterParams = new DynamicParameters();
                    List<string> filters = new List<string>();

                   
                    if (!string.IsNullOrEmpty(promoType) && promoType.ToUpper() != "ALL")
                    {
                        filters.Add("promo_type = @PromoType");
                        filterParams.Add("PromoType", promoType);
                    }
                    
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    {
                        filters.Add("created_at BETWEEN @Start AND @End");
                        filterParams.Add("Start", startDate + " 00:00:00"); 
                        filterParams.Add("End", endDate + " 23:59:59");    
                    }

                    string whereClause = filters.Count > 0 ? " WHERE " + string.Join(" AND ", filters) : "";

                
                    string grandTotalSql = "SELECT COUNT(*) FROM `ml_raffle`.`registered_entries` ";
                    var totalInDb = await raffleCon.ExecuteScalarAsync<int>(grandTotalSql);

                    
                    string countSql = $"SELECT COUNT(*) FROM `ml_raffle`.`registered_entries` {whereClause}";
                    var filteredTotal = await raffleCon.ExecuteScalarAsync<int>(countSql, filterParams);

                   
                    string uniqueCountSql = $@"
                        SELECT COUNT(*) FROM (
                            SELECT 1
                            FROM `ml_raffle`.`registered_entries`
                            {whereClause}
                            GROUP BY 
                                REGEXP_REPLACE(reference_no, '-[0-9]+$', ''), 
                                transaction_type, 
                                transaction_date
                        ) AS t";
                    var uniqueCustomers = await raffleCon.ExecuteScalarAsync<int>(uniqueCountSql, filterParams, commandTimeout: 60);
                    string branchCountSql = $@"
                                        SELECT 
                                            b.name AS branch_name,
                                            GROUP_CONCAT(CONCAT(service_name, ' (', service_count, ')') SEPARATOR ', ') AS service_breakdown,
                                            SUM(service_count) AS total
                                        FROM (
                                            SELECT 
                                                r.branch_id,
                                                b.name,
                                                r.service_name,
                                                COUNT(*) AS service_count
                                            FROM `ml_raffle`.`registered_entries` r
                                            LEFT JOIN `ml_raffle`.`branch` b ON r.branch_id = b.branch_id
                                            {whereClause}
                                            GROUP BY r.branch_id, r.service_name
                                        ) AS service_totals
                                        JOIN `ml_raffle`.`branch` b ON service_totals.branch_id = b.branch_id
                                        GROUP BY service_totals.branch_id
                                        ORDER BY total DESC";

                    var branchCounts = await raffleCon.QueryAsync(branchCountSql, filterParams, commandTimeout: 60);


                    string serviceCountSql = $@"
                            SELECT 
                                r.service_name,
                                COUNT(*) AS total
                            FROM `ml_raffle`.`registered_entries` r
                            {whereClause}
                            GROUP BY r.service_name
                            ORDER BY total DESC
                            ";

                    var serviceCounts = await raffleCon.QueryAsync(serviceCountSql, filterParams, commandTimeout: 60);



                   string typeCountSql = $@"
                            SELECT 
                                transaction_type,
                                GROUP_CONCAT(CONCAT(service_name, ' (', service_count, ')') SEPARATOR ', ') AS service_breakdown,
                                SUM(service_count) AS count -- Using 'count' to match your React 'dataKey'
                            FROM (
                                SELECT 
                                    r.transaction_type,
                                    r.service_name,
                                    COUNT(*) AS service_count
                                FROM `ml_raffle`.`registered_entries` r
                                {whereClause}
                                GROUP BY r.transaction_type, r.service_name
                            ) AS detail_totals
                            GROUP BY transaction_type
                            ORDER BY count DESC;
                            ";

                    var typeCounts = await raffleCon.QueryAsync(typeCountSql, filterParams, commandTimeout: 60);

                    string promoCountSql = $@"
                            SELECT 
                                r.promo_type,
                                COUNT(*) AS total
                            FROM `ml_raffle`.`registered_entries` r
                            {whereClause}
                            GROUP BY r.promo_type
                            ORDER BY total DESC
                            ";

                    var promoCounts = await raffleCon.QueryAsync(promoCountSql, filterParams, commandTimeout: 60);

                    string topRegistrantsSql = $@"
                            SELECT 
                                full_name AS name, 
                                COUNT(*) AS total
                            FROM `ml_raffle`.`registered_entries`
                            {whereClause}
                            GROUP BY full_name
                            ORDER BY total DESC";

                    var topRegistrants = await raffleCon.QueryAsync(topRegistrantsSql, filterParams, commandTimeout: 60);


                    var dataParams = new DynamicParameters(filterParams);
                    dataParams.Add("Limit", limit);
                    dataParams.Add("Offset", offset);

                    string dataSql = $@"
                                SELECT 
                                    r.*,
                                    b.name AS branch_name,
                                    a.name AS area_name,
                                    rg.name AS region_name,
                                    z.name AS zone_name
                                FROM `ml_raffle`.`registered_entries` r
                                LEFT JOIN `ml_raffle`.`branch` b ON r.branch_id = b.branch_id
                                LEFT JOIN `ml_raffle`.`areas` a ON b.area_id = a.area_id
                                LEFT JOIN `ml_raffle`.`regions` rg ON a.region_id = rg.region_id
                                LEFT JOIN `ml_raffle`.`zones` z ON rg.zone_id = z.zone_id
                                {whereClause}
                                ORDER BY r.id DESC
                                LIMIT @Limit OFFSET @Offset";

                    var posts = await raffleCon.QueryAsync(dataSql, dataParams, commandTimeout: 60);

                    return Ok(new
                    {
                        success = true,
                        data = posts,
                        total = totalInDb,
                        matchCount = filteredTotal,
                        uniqueTotal = uniqueCustomers,
                        currentPage = currentPage,
                        branchSummary = branchCounts,
                        serviceSummary = serviceCounts,
                        typeSummary = typeCounts,
                        promoSummary = promoCounts,
                        registrantSummary = topRegistrants,
                        pageSize = limit
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"Database Error: {ex.Message}");
                return Ok(new
                {
                    success = false,
                    message = "The server is currently processing a high volume of data. Please click retry to continue.",
                    failedPage = page, 
                    data = new List<object>()
                });
            }
        }

        // NEW FAST ENDPOINT: Use this for the "Loop" in React
        [HttpGet("AllRegisteredDataOnly")]
        public async Task<IActionResult> GetAllRegistrationsDataOnly(
            [FromQuery] string? startDate = null,
            [FromQuery] string? endDate = null,
            [FromQuery] int? lastId = null, // Accept the ID of the last record from the previous batch
            [FromQuery] int pageSize = 1000,
            [FromQuery] string promoType = "ALL")
        {
            int limit = pageSize < 1 ? 1000 : pageSize;

            try
            {
                using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    var filterParams = new DynamicParameters();
                    List<string> filters = new List<string>();

                    // 1. Standard Filters
                    if (!string.IsNullOrEmpty(promoType) && promoType.ToUpper() != "ALL")
                    {
                        filters.Add("r.promo_type = @PromoType");
                        filterParams.Add("PromoType", promoType);
                    }
                    if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate))
                    {
                        filters.Add("r.created_at BETWEEN @Start AND @End");
                        filterParams.Add("Start", startDate + " 00:00:00");
                        filterParams.Add("End", endDate + " 23:59:59");
                    }

                    // 2. The "Seek" Logic: If we have a lastId, only get records with a smaller ID
                    // In AllRegisteredDataOnly
                    if (lastId.HasValue && lastId > 0)
                    {
                        filters.Add("r.id < @LastId");
                        filterParams.Add("LastId", lastId.Value); // Ensure we use .Value
                    }

                    string whereClause = filters.Count > 0 ? " WHERE " + string.Join(" AND ", filters) : "";

                    // 3. Optimized Query
                    string dataSql = $@"
                SELECT r.*, b.name AS branch_name, a.name AS area_name, 
                       rg.name AS region_name, z.name AS zone_name
                FROM `ml_raffle`.`registered_entries` r
                LEFT JOIN `ml_raffle`.`branch` b ON r.branch_id = b.branch_id
                LEFT JOIN `ml_raffle`.`areas` a ON b.area_id = a.area_id
                LEFT JOIN `ml_raffle`.`regions` rg ON a.region_id = rg.region_id
                LEFT JOIN `ml_raffle`.`zones` z ON rg.zone_id = z.zone_id
                {whereClause}
                ORDER BY r.id DESC 
                LIMIT @Limit";

                    filterParams.Add("Limit", limit);
                    var posts = await raffleCon.QueryAsync(dataSql, filterParams, commandTimeout: 120);

                    return Ok(new { success = true, data = posts });
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"Database Error: {ex.Message}");
                return Ok(new { success = false, message = "Server busy. Please retry.", data = new List<object>() });
            }
        }

        [HttpGet("GetUsdRate")]
        public async Task<IActionResult> GetUsdRate()
        {
            try
            {
                using (var forexCon = new MySqlConnection(Connection.Instance.ForexConnection))
                {
                    await forexCon.OpenAsync();

                    decimal phpToUsdRate = await forexCon.QueryFirstOrDefaultAsync<decimal?>(@"
                            SELECT ROUND(rate, 2) AS rate
                            FROM ml_forex.globalratelogs
                            WHERE currency = 'USD'
                              AND remarks LIKE '%Overriden%'
                            ORDER BY systemcreated DESC
                            LIMIT 1;
                        ") ?? 0;

                    _logger.Info($"Fetched overridden USD rate via API: {phpToUsdRate}");

                    if (phpToUsdRate <= 0)
                    {
                        return Ok(new Response
                        {
                            code = 404,
                            message = "No valid overridden USD rate found.",
                            data = null
                        });
                    }

                    return Ok(new Response
                    {
                        code = 200,
                        message = "Success",
                        data = phpToUsdRate
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.Error("Error fetching overridden USD rate.", ex);
                return Ok(new Response
                {
                    code = 500,
                    message = "An error occurred while fetching the rate.",
                    data = ex.ToString() // ⚠ remove in production
                });
            }
        }

    }
}
