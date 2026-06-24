using Dapper;
using log4net;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System;
using System.Data;
using static RaffleWebApi.Controllers.CronJob.SyncService;

namespace RaffleWebApi.Controllers.RaffleRegistrationEntry
{
    public class MilyonaryoRegistrationController : Controller
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(MilyonaryoRegistrationController));
        private readonly IConfiguration _config;

        string kpxtableWU = Connection.Instance.kpxtableWU;
        string dbNamed = SystemConfig.Instance.Wallet_GTU_Table;
        string dbName = Connection.Instance.WesternUnion_DB;

        public MilyonaryoRegistrationController(IConfiguration config)
        {
            _config = config;
        }

        [HttpPost("api/v1/MilyonaryoEntry")]
        public IActionResult Register([FromBody] raffleEntry customer)
        {
            _logger.Info("Starting RegisterEntry process...");

            string type = customer.transaction_type?.ToUpper();
            _logger.Info($"Transaction type received: {type}");
            string serviceName = customer.service_name;

            DateTime trxDate = DateTime.Parse(customer.transaction_date.ToString());
            string trxDateStr = trxDate.ToString("yyyy-MM-dd");
            string NormalizeName(string input) =>
                     string.IsNullOrWhiteSpace(input)
                         ? string.Empty
                         : string.Join(" ", input.Trim().ToUpper().Split(' ', StringSplitOptions.RemoveEmptyEntries));
         

               using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
            using (var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection))
            using (var qclCon = new MySqlConnection(Connection.Instance.QCLConnection))
            using (var loansCon = new MySqlConnection(Connection.Instance.LoansConnection))

            {
                raffleCon.Open();
                kpxCon.Open();
                qclCon.Open();
                loansCon.Open();
                _logger.Info("Database connections opened.");

                using var transaction = raffleCon.BeginTransaction(IsolationLevel.ReadCommitted);

                try
                {
                    dynamic fetchedInfo = null;


                    var excludedServices = new[] { "QCL", "ML LOANS", "MCASH", "ML POS", "BILLS PAYMENT", "INSURANCE", "ELOAD", "DOMESTIC"};

                    if (!excludedServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase))
                    {
                        // 🔹 Non-QCL → KPX query
                        _logger.Info("Running KPX reference check...");
                        var checkReferenceQuery = $@"
                            SELECT 
                                mb.name AS branch_name,
                                ma.name AS area_name,
                                mz.name AS zone_name,
                                mr.name AS region_name,
                                pt.contact_number AS contactNo,
                                pt.currency AS currency,
                                ROUND((pt.principal_amount / 100000), 2) AS principalAmount,
                                pt.partner_id AS partnerId,
                                pt.branch_id AS branch_id,
                                p.name AS partnerName,
                                CONCAT_WS(' ', pt.sender_first_name, pt.sender_middle_name, pt.sender_last_name) AS customer_name
                            FROM {dbName}.{kpxtableWU} pt
                            INNER JOIN {dbName}.partner p ON p.partner_id = pt.partner_id
                            INNER JOIN {dbName}.`branch` mb ON mb.branch_id = pt.branch_id
                            LEFT JOIN {dbName}.`area` ma ON ma.area_id = mb.area_id
                            LEFT JOIN {dbName}.`region` mr ON mr.region_id = ma.region_id
                            LEFT JOIN {dbName}.`zone` mz ON mz.zone_id = mr.zone_id
                            WHERE pt.partner_reference_number = @ReferenceNo
                              AND p.name = @PartnerName
                              AND pt.type = @TransactionType
                              AND (
                                   (@TransactionType = 'SENDOUT'
                                    AND pt.status = 'SENT'
                                    AND pt.sent_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                    AND pt.sent_date <  DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                   )
                                OR (@TransactionType = 'PAYOUT'
                                    AND pt.status = 'CLAIMED'
                                    AND pt.claimed_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                    AND pt.claimed_date <  DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                   )
                              )
                            LIMIT 1;";

                        fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(checkReferenceQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            PartnerName = customer.service_name?.Trim(),
                            TransactionType = type,
                            TransactionDate = customer.transaction_date
                        });

                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found in KPX system.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found.", data = null });
                        }

                        // 🔹 Amount validation (non-QCL only)
                        string partner = (fetchedInfo.partnerName ?? "").Trim().ToUpper();
                        if (!string.IsNullOrEmpty(partner))
                        {
                            string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                            decimal dbAmount = fetchedInfo.principalAmount ?? 0;

                            if (customer.amount != dbAmount)
                            {
                                _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. Entered: {customer.amount}, Expected: {dbAmount} {dbCurrency}");
                                return Ok(new Response
                                {
                                    code = 400,
                                    message = "The entered amount does not match our records.",
                                    data = null
                                });
                            }
                        }
                        if (type == "SENDOUT" || type == "PAYOUT")
                        {


                            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                            {
                                _logger.Warn($"Customer name/contact mismatch for reference '{customer.reference_no}'. " +
                                                $"DB Name: '{dbNameNormalized}', Req Name: '{reqNameNormalized}', " +
                                                $"DB Contact: '{dbContactTrimmed}', Req Contact: '{reqContactTrimmed}'");

                                return Ok(new Response
                                {
                                    code = 400,
                                    message = "Provided customer name or contact number does not match transaction record.",
                                    data = null
                                });
                            }
                        }
                    }
                    else if (string.Equals(serviceName, "DOMESTIC", StringComparison.OrdinalIgnoreCase))
                    {
                        // 🔹 QCL → run QCL query
                        _logger.Info("Running POS reference check...");

                        string baseQuery = $@"
                            SELECT
                              pt.transaction_code AS  transaction_code,
                              pt.sendout_date AS transaction_date,
                                  mb.name AS branch_name,
                                  ma.name AS area_name,
                                  mz.name AS zone_name,
                                  mr.name AS region_name,
                                  pt.sender_cellphone_number AS contactNo,
                                  pt.currency AS currency,
                                  ROUND((pt.principal_amount / 100000), 2) AS principalAmount,
                                  pt.sendout_branch_id AS branch_id,
                                  CONCAT_WS(' ', pt.sender_first_name, pt.sender_middle_name, pt.sender_last_name) AS customer_name
                            FROM {dbName}.moneyTransfer pt
                            INNER JOIN {dbName}.`branch` mb ON mb.branch_id = pt.sendout_branch_id
                            LEFT JOIN {dbName}.`area` ma ON ma.area_id = mb.area_id
                            LEFT JOIN {dbName}.`region` mr ON mr.region_id = ma.region_id
                            LEFT JOIN {dbName}.`zone` mz ON mz.zone_id = mr.zone_id
                            WHERE pt.transaction_code = @ReferenceNo
                            AND pt.status = 'CLAIMED'
                            AND pt.sendout_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                            AND pt.sendout_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                            LIMIT 1;";

                        fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(baseQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            TransactionType = type,
                            TransactionDate = customer.transaction_date
                        });


                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found in DOMESTIC system.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found in POS system.", data = null });
                        }

                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;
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


                        // 🔹 Unified name/contact validation (rules differ by service)
                        if (type == "SENDOUT")
                        {


                            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                            {
                                _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in DOMESTIC. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                                return Ok(new Response
                                {
                                    code = 400,
                                    message = $"Provided customer details do not match {type} transaction record.",
                                    data = null
                                });
                            }
                        }
                    }
                    else if (string.Equals(serviceName, "QCL", StringComparison.OrdinalIgnoreCase))
                    {
                        // 🔹 QCL → run QCL query
                        _logger.Info("Running QCL reference check...");

                        string baseQuery = @"
                            SELECT DISTINCT 
                                p.customer_name AS customer_name,
                                p.contact_number AS  contactNo,
                                'PHP' AS currency,
                                'QCL' AS serviceName,
                                ROUND(p.loan_value, 2) AS  principalAmount,
                                b.branch_name AS branch_name,
                                z.name AS zone_name,
                                r.name AS region_name,
                                a.name AS area_name,
                                p.kpx_branch_id AS branch_id
                            FROM ml_jewellers_sequelize.prendas AS p
                            LEFT JOIN ml_jewellers_sequelize.prenda_items AS pis ON p.id = pis.prenda_id
                            LEFT JOIN ml_jewellers_sequelize.branches AS b ON p.kpx_branch_id = b.kpx_branch_id
                            LEFT JOIN ml_jewellers_sequelize.areas AS a ON b.kpx_area_id = a.kpx_area_id
                            LEFT JOIN ml_jewellers_sequelize.regions AS r ON a.kpx_region_id = r.kpx_region_id
                            LEFT JOIN ml_jewellers_sequelize.zones AS z ON r.kpx_zone_id = z.kpx_zone_id 
                            WHERE p.ptn_number = @ReferenceNo ";


                        // 🔹 filter by QCL transaction type



                        // build filters same way as non-QCL, but per type
                        string TransTypeQCL;

                        switch (type)
                        {
                            case "PRENDA":
                                TransTypeQCL = @"
                                            AND p.granted_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.granted_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.status <> 'UNPOSTED'";
                                break;

                            case "REMATADO":
                                TransTypeQCL = @"
                                            AND p.pull_out_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.pull_out_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.pull_out_date IS NOT NULL
                                            AND p.status <> 'UNPOSTED'";
                                break;

                            case "LUKAT":
                                TransTypeQCL = @"
                                            AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.lukat_date_paid IS NOT NULL
                                            AND p.status <> 'UNPOSTED'";
                                break;

                            case "RENEW":
                                TransTypeQCL = @"
                                            AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.employee_renewal_anywhere IS NULL
                                            AND p.status <> 'UNPOSTED'";
                                break;

                            case "RENEWAL ANYWHERE":
                                TransTypeQCL = @"
                                            AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.employee_renewal_anywhere IS NOT NULL
                                            AND p.status <> 'UNPOSTED'";
                                break;

                            default:
                                TransTypeQCL = @"
                                            AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                                            AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            AND p.status <> 'UNPOSTED'
                                            AND p.prenda_transaction_type = @TransactionType";
                                break;
                        }


                        string qclQuery = $"{baseQuery} {TransTypeQCL} LIMIT 1;";

                        fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(qclQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            TransactionType = type,
                            TransactionDate = customer.transaction_date
                        });
                     

                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found in QCL system.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found in QCL system.", data = null });
                        }

                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;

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


                        // 🔹 Unified name/contact validation (rules differ by service)
                        if (type == "PRENDA" || type == "REMATADO" || type == "LUKAT" ||
                            type == "RENEW" || type == "RENEWAL ANYWHERE")
                        {


                            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                            {
                                _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in QCL. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                                return Ok(new Response
                                {
                                    code = 400,
                                    message = $"Provided customer details do not match {type} transaction record.",
                                    data = null
                                });
                            }
                        }
                    }
                    else if (string.Equals(serviceName, "ML POS", StringComparison.OrdinalIgnoreCase))
                    {
                        // 🔹 QCL → run QCL query
                        _logger.Info("Running POS reference check...");

                        string baseQuery = @"
                             SELECT DISTINCT 
                                          p.reference_number AS ref_no,
                                          p.transaction_date AS transaction_date,
                                          p.transaction_type AS transaction_Type,
                                          p.customer_name AS customer_name,
                                          p.contact_number AS  contactNo,
                                          'PHP' AS currency,
                                          'POS' AS serviceName,
                                          ROUND(p.amount_paid, 2) AS  principalAmount,
                                          b.branch_name AS branch_name,
                                          z.name AS zone_name,
                                          r.name AS region_name,
                                          a.name AS area_name,
                                          p.branch_id AS branch_id
                                      FROM ml_jewellers_sequelize.sales AS p
                                      LEFT JOIN ml_jewellers_sequelize.prenda_items AS pis ON p.id = pis.prenda_id
                                      LEFT JOIN ml_jewellers_sequelize.branches AS b ON p.branch_id = b.kpx_branch_id
                                      LEFT JOIN ml_jewellers_sequelize.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                      LEFT JOIN ml_jewellers_sequelize.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                      LEFT JOIN ml_jewellers_sequelize.zones AS z ON r.kpx_zone_id = z.kpx_zone_id 
                                       WHERE p.reference_number = @ReferenceNo
                                        AND p.transaction_type ='OUTRIGHT SALE'
                                        AND p.status = 'OPEN' 
                                        AND p.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                                                               AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)LIMIT 1;";

                        fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(baseQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            TransactionType = type,
                            TransactionDate = customer.transaction_date
                        });
                

                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found in POS system.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found in POS system.", data = null });
                        }

                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;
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
                        if (customer.amount < 5000)
                        {
                            _logger.Warn($"Amount too low for reference '{customer.reference_no}'. Entered: {dbAmount} {dbCurrency}");
                            return Ok(new Response
                            {
                                code = 400,
                                message = "Amount must not be less than 5000 PHP equivalent.",
                                data = null
                            });
                        }


                        // 🔹 Unified name/contact validation (rules differ by service)
                        if (type == "OUTRIGHT SALE")
                        {


                            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                            {
                                _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in POS. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                                return Ok(new Response
                                {
                                    code = 400,
                                    message = $"Provided customer details do not match {type} transaction record.",
                                    data = null
                                });
                            }
                        }
                    }
                    else if (string.Equals(serviceName, "INSURANCE", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.Info("Running INSURANCE reference check...");

                        string insuranceQuery = string.Empty;

                        if (string.Equals(type, "MEDICARE", StringComparison.OrdinalIgnoreCase))
                        {
                            insuranceQuery = @"
                                            SELECT DISTINCT 
                                              p.reference_number AS ref_no,
                                              p.transaction_date AS transaction_date,
                                              'MEDICARE' AS transaction_Type,
                                              p.customer_name AS customer_name,
                                              p.contact_number AS contactNo,
                                              'PHP' AS currency,
                                              'INSURANCE' AS serviceName,
                                              ROUND(p.total_amount, 2) AS principalAmount,
                                              b.branch_name AS branch_name,
                                              z.name AS zone_name,
                                              r.name AS region_name,
                                              a.name AS area_name,
                                              p.kpx_branch_id AS branch_id
                                            FROM ml_jewellers_sequelize.dengue_rx AS p
                                            LEFT JOIN ml_jewellers_sequelize.branches AS b ON p.kpx_branch_id = b.kpx_branch_id
                                            LEFT JOIN ml_jewellers_sequelize.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                            LEFT JOIN ml_jewellers_sequelize.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                            LEFT JOIN ml_jewellers_sequelize.zones AS z ON r.kpx_zone_id = z.kpx_zone_id 
                                            WHERE p.status = 'ACTIVE'
                                              AND p.reference_number = @ReferenceNo
                                              AND p.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                                                                        AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            LIMIT 1;";
                        }
                        else if (string.Equals(type, "PHILLIFE", StringComparison.OrdinalIgnoreCase))
                        {
                            insuranceQuery = @"
                                            SELECT DISTINCT 
                                              p.reference_number AS ref_no,
                                              p.transaction_date AS transaction_date,
                                              'PHILLIFE' AS transaction_Type,
                                              p.customer_name AS customer_name,
                                              p.contact_number AS contactNo,
                                              'PHP' AS currency,
                                              'INSURANCE' AS serviceName,
                                              ROUND(p.total_amount, 2) AS principalAmount,
                                              b.branch_name AS branch_name,
                                              z.name AS zone_name,
                                              r.name AS region_name,
                                              a.name AS area_name,
                                              p.kpx_branch_id AS branch_id
                                            FROM ml_jewellers_sequelize.er_guards AS p
                                            LEFT JOIN ml_jewellers_sequelize.branches AS b ON p.kpx_branch_id = b.kpx_branch_id
                                            LEFT JOIN ml_jewellers_sequelize.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                            LEFT JOIN ml_jewellers_sequelize.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                            LEFT JOIN ml_jewellers_sequelize.zones AS z ON r.kpx_zone_id = z.kpx_zone_id 
                                            WHERE p.status = 'ACTIVE'
                                              AND p.reference_number = @ReferenceNo
                                              AND p.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                                                                        AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                            LIMIT 1;";
                        }
                        else if (string.Equals(type, "PERSONAL ACCIDENTS", StringComparison.OrdinalIgnoreCase))
                        {
                            insuranceQuery = @"
                                        SELECT DISTINCT 
                                          p.reference_number AS ref_no,
                                          p.transaction_date AS transaction_date,
                                          'PERSONAL ACCIDENTS' AS transaction_Type,
                                          p.customer_name AS customer_name,
                                          p.contact_number AS contactNo,
                                          'PHP' AS currency,
                                          'INSURANCE' AS serviceName,
                                          ROUND(p.total_amount, 2) AS principalAmount,
                                          b.branch_name AS branch_name,
                                          z.name AS zone_name,
                                          r.name AS region_name,
                                          a.name AS area_name,
                                          p.kpx_branch_id AS branch_id
                                        FROM ml_jewellers_sequelize.personal_accidents AS p
                                        LEFT JOIN ml_jewellers_sequelize.branches AS b ON p.kpx_branch_id = b.kpx_branch_id
                                        LEFT JOIN ml_jewellers_sequelize.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                        LEFT JOIN ml_jewellers_sequelize.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                        LEFT JOIN ml_jewellers_sequelize.zones AS z ON r.kpx_zone_id = z.kpx_zone_id 
                                        WHERE p.status = 'ACTIVE'
                                          AND p.reference_number = @ReferenceNo
                                          AND p.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                                                                    AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                        LIMIT 1;";
                        }
                        else
                        {
                            _logger.Warn($"Unknown Insurance type '{type}'");
                            return Ok(new Response { code = 400, message = $"Unsupported Insurance type '{type}'", data = null });
                        }

                        // Execute the chosen insurance query
                        fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(insuranceQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            TransactionDate = customer.transaction_date
                        });

                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found for Insurance type '{type}'.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found in Insurance system.", data = null });
                        }

                        // 🔹 Validate amount
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                        if (customer.amount != dbAmount)
                        {
                            _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. Entered: {customer.amount}, Expected: {dbAmount} PHP");
                            return Ok(new Response { code = 400, message = "The entered amount does not match our records.", data = null });
                        }

                        // 🔹 Basic name/contact validation
                        string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                        string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                        string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                        string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                        if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                        {
                            _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in Insurance. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                            return Ok(new Response
                            {
                                code = 400,
                                message = $"Provided customer details do not match {type} transaction record.",
                                data = null
                            });
                        }
                    }

                    else if (string.Equals(serviceName, "ML LOANS", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.Info("Running ML LOANS reference check...");

                        var loanTypeMap = new Dictionary<string, int>
                                {
                                    { "CAR LOAN", 1 },
                                    { "MOTOR LOAN", 2 },
                                    { "HOME LOAN", 3 },
                                    { "SMALL BUSINESS LOAN", 4 },
                                    { "PENSIONERS LOAN", 5 },
                                    { "SALARY LOAN", 7 }
                                };

                        List<int> typeIds = new List<int>();

                        if (!string.IsNullOrEmpty(type) && loanTypeMap.ContainsKey(type))
                        {
                            typeIds.Add(loanTypeMap[type]);
                        }
                        else if (!string.IsNullOrEmpty(type) && type.Contains(","))
                        {
                            foreach (var t in type.Split(","))
                            {
                                if (loanTypeMap.ContainsKey(t.Trim()))
                                    typeIds.Add(loanTypeMap[t.Trim()]);
                            }
                        }

                        if (typeIds.Count == 0)
                        {
                            _logger.Warn($"Invalid loan transaction type: {type}");
                            return Ok(new Response { code = 400, message = "Invalid loan transaction type", data = null });
                        }

                        string ids = string.Join(",", typeIds);

                        string checkLoansReferenceQuery = $@"
                                    SELECT 
                                        t.full_name AS customer_name,
                                        t.contact_number AS contactNo,
                                        ROUND(t.amount_paid, 2) AS principalAmount,
                                        'PHP' AS currency,
                                        b.branch_name,
                                        a.name AS area_name,
                                        r.name AS region_name,
                                        z.name AS zone_name,
                                        t.p_branch_id AS branch_id,
                                        lt.loan_type_name AS transactionType,
                                        'ML LOANS' AS serviceName
                                    FROM mlloansdb.transactions AS t
                                    LEFT JOIN mlloansdb.branches AS b ON t.p_branch_id = b.kpx_branch_id
                                    LEFT JOIN mlloansdb.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                    LEFT JOIN mlloansdb.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                    LEFT JOIN mlloansdb.zones AS z ON r.kpx_zone_id = z.kpx_zone_id
                                    LEFT JOIN mlloansdb.loan_types AS lt ON t.transaction_sub_type = lt.id
                                    WHERE t.ref_num = @ReferenceNo
                                      AND t.transaction_sub_type IN ({ids})
                                      AND t.status <> 'CANCELLED'
                                      AND t.date_processed BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                                                               AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                                    LIMIT 1;";

                        fetchedInfo = loansCon.QueryFirstOrDefault<dynamic>(checkLoansReferenceQuery, new
                        {
                            ReferenceNo = customer.reference_no?.Trim(),
                            TransactionDate = customer.transaction_date
                        });

                     

                        if (fetchedInfo == null)
                        {
                            _logger.Warn($"Reference number '{customer.reference_no}' not found in ML LOANS system.");
                            return Ok(new Response { code = 404, message = $"Reference '{customer.reference_no}' not found in ML LOANS system.", data = null });
                        }
                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;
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


                        // ✅ Do the customer validation here


                        if (type == "CAR LOAN" || type == "MOTOR LOAN" || type == "HOME LOAN" ||
                                  type == "PENSIONERS LOAN" || type == "SALARY LOAN")
                        {


                            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
                            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
                            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
                            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

                            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
                            {
                                _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in ML LOANS. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                                return Ok(new Response
                                {
                                    code = 400,
                                    message = $"Provided customer details do not match  {type} transaction record.",
                                    data = null
                                });
                            }
                        }
                    }
                    try
                    {
                        if (serviceName.Equals("MCASH", StringComparison.OrdinalIgnoreCase) ||
                            serviceName.Equals("ELOAD", StringComparison.OrdinalIgnoreCase) ||
                            serviceName.Equals("BILLS PAYMENT", StringComparison.OrdinalIgnoreCase))
                        {
                            var validationResult = ValidateWalletOrBills(raffleCon, kpxCon, dbName, customer, type, serviceName);

                            if (validationResult is Response resp)
                                return Ok(resp); // return to FE immediately

                            fetchedInfo = validationResult; // otherwise, proceed with insert

                        }
                    }
                    catch (RaffleEntryNotReadyException rex)
                    {
                        _logger.Warn($"Raffle entry threshold not yet reached for {serviceName}.", rex);

                        transaction.Commit(); // Commit the inserted row in entry_count

                        return Ok(new Response
                        {
                            code = 202,
                            message = rex.Message,
                            data = null
                        });
                    }


                    int raffleEntries = 2;
                    string[] singleEntryServices = { "ELOAD", "MCASH", "BILLS PAYMENT", "ML LOANS","ML POS","INSURANCE" };

                    if (singleEntryServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase))
                    {
                        raffleEntries = 1;
                    }

                    if (string.Equals(serviceName, "QCL", StringComparison.OrdinalIgnoreCase) &&
                        (string.Equals(type, "PRENDA", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(type, "RENEW", StringComparison.OrdinalIgnoreCase)))
                    {
                        raffleEntries = 3;
                    }
                    else if (excludedServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase) &&
                             string.Equals(type, "SENDOUT", StringComparison.OrdinalIgnoreCase) &&
                             string.Equals(serviceName, "DOMESTIC", StringComparison.OrdinalIgnoreCase))
                    {
                        raffleEntries = 2;
                    }


                    // 🔹 Insert raffle entry
                    _logger.Info("Reference found, preparing insert...");

                    uint BranchID = fetchedInfo?.branch_id != null ? (uint)fetchedInfo.branch_id : 0;

                    for (int i = 0; i < raffleEntries; i++)
                    {
                        // ✅ Use original referenceNo for single-entry services
                        string refNoToInsert = raffleEntries == 1
                            ? customer.reference_no
                            : $"{customer.reference_no}-{i + 1}";

                        var result = raffleCon.Execute(
                            Queries.Instance.insert_milyonaryo_Entry,
                            new
                            {
                                fullName = customer.full_name.ToUpper(),
                                referenceNo = refNoToInsert,
                                transactionType = customer.transaction_type,
                                serviceName = customer.service_name,
                                Address = customer.address,
                                Amount = customer.amount,
                                contactNo = customer.contact_no,
                                transactionDate = customer.transaction_date,
                                Currency = fetchedInfo?.currency,
                                Policy = customer.policy,
                                BranchId = BranchID,
                                PromoType = customer.promo_type
                            },
                            transaction, 180, CommandType.StoredProcedure
                        );

                        if (result != 1)
                        {
                            transaction.Rollback();
                            return Ok(new Response { code = 400, message = "Insert failed.", data = null });
                        }
                    }

                    transaction.Commit();

                    return Ok(new Response
                    {
                        code = 200,
                        message = $"Thank you! Your {serviceName} {type} transaction has been successfully registered. You’ve earned {raffleEntries} raffle entries.",
                        data = null
                    });
                }



                catch (Exception ex)
                {
                    transaction.Rollback();

                    if (ex is MySql.Data.MySqlClient.MySqlException mysqlEx && mysqlEx.Number == 1062)
                    {
                        _logger.Warn($"Duplicate raffle entry detected for RefNo '{customer.reference_no}' / Service '{customer.service_name}'.");

                        return Ok(new Response
                        {
                            code = 409, // Conflict
                            message = $"Reference number '{customer.reference_no}' already exists.",
                            data = null
                        });
                    }

                    _logger.Error("Unhandled error during RegisterEntry process.", ex);

                    return Ok(new Response
                    {
                        code = 500,
                        message = "Unexpected error occurred. Please contact support if the issue persists.",
                        data = null // ⚡ hide raw exception from FE, safer
                    });
                }

            }


        }

        private dynamic ValidateWalletOrBills(IDbConnection raffleCon, IDbConnection kpxCon, string dbName, raffleEntry customer, string type, string serviceName)
        {
            dynamic fetchedInfo = null;

            // 🔹 Fetch the transaction record
            if (serviceName.Equals("MCASH", StringComparison.OrdinalIgnoreCase))
            {
                string query = $@"SELECT mt.mobile_number AS contactNo,
                                ROUND((mt.amount / 100000), 2) AS principalAmount,
                                CONCAT_WS(' ', mt.first_name, mt.middle_name, mt.last_name) AS customer_name,
                                'MCASH' AS serviceName,
                                'PHP' AS currency
                         FROM {dbName}.mlweb_topup AS mt
                         WHERE mt.transaction_code = @ReferenceNo
                           AND mt.payment_status = 'PAID'
                           AND mt.top_up_status = 'COMPLETE'
                           AND mt.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                           AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                         LIMIT 1;";

                fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(query, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionDate = customer.transaction_date
                });
            }
            else if (serviceName.Equals("ELOAD", StringComparison.OrdinalIgnoreCase))
            {
                string query = $@"SELECT mb.name AS branch_name,
                                 ma.name AS area_name,
                                 mz.name AS zone_name,
                                 mr.name AS region_name,
                                 pt.mobile_number AS contactNo,
                                 'PHP' AS currency,
                                 ROUND((pt.amount / 100000), 2) AS principalAmount,
                                 CAST(pt.branch_code AS UNSIGNED) AS branch_id,
                                 CONCAT_WS(' ', pt.first_name, pt.middle_name, pt.last_name) AS customer_name
                          FROM {dbName}.mlweb_eload pt
                          INNER JOIN {dbName}.branch mb ON mb.code = pt.branch_code
                          LEFT JOIN {dbName}.area ma ON ma.area_id = mb.area_id
                          LEFT JOIN {dbName}.region mr ON mr.region_id = ma.region_id
                          LEFT JOIN {dbName}.zone mz ON mz.zone_id = mr.zone_id
                          WHERE pt.reference_number = @ReferenceNo
                            AND pt.payment_status = 'PAID'
                            AND pt.load_status = 'POSTED'
                            AND pt.transaction_date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                            AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                          LIMIT 1;";

                fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(query, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionDate = customer.transaction_date
                });
            }
            else if (serviceName.Equals("BILLS PAYMENT", StringComparison.OrdinalIgnoreCase))
            {
                string query = $@"SELECT mb.name AS branch_name,
                                 ma.name AS area_name,
                                 mz.name AS zone_name,
                                 mr.name AS region_name,
                                 pt.payor_contact_number AS contactNo,
                                 pt.currency AS currency,
                                 ROUND((pt.principal_amount / 100000), 2) AS principalAmount,
                                 pt.partner_id AS partnerId,
                                 pt.branch_id AS branch_id,
                                 CONCAT_WS(' ', pt.payor_first_name, pt.payor_middle_name, pt.payor_last_name) AS customer_name
                          FROM {dbName}.payment pt
                          INNER JOIN {dbName}.branch mb ON mb.branch_id = pt.branch_id
                          LEFT JOIN {dbName}.area ma ON ma.area_id = mb.area_id
                          LEFT JOIN {dbName}.region mr ON mr.region_id = ma.region_id
                          LEFT JOIN {dbName}.zone mz ON mz.zone_id = mr.zone_id
                          WHERE pt.reference_number = @ReferenceNo
                            AND pt.status = 'POSTED'
                            AND pt.date BETWEEN DATE_FORMAT(@TransactionDate, '%Y-%m-01') 
                            AND DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                          LIMIT 1;";

                fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(query, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionDate = customer.transaction_date
                });
            }
       
            if (fetchedInfo == null)
            {
                _logger.Warn($"Reference '{customer.reference_no}' not found in {serviceName} system.");
                return new Response
                {
                    code = 404,
                    message = $"Reference '{customer.reference_no}' not found in {serviceName} system.",
                    data = null
                };
            }
            string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
            decimal dbAmount = fetchedInfo.principalAmount ?? 0;

            if (customer.amount != dbAmount)
            {
                _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. Entered: {customer.amount}, Expected: {dbAmount} {dbCurrency}");
                return new Response
                {
                    code = 400,
                    message = $"The entered amount does not match our records.",
                    data = null
                };
            }



            // 🔹 Validate name/contact
            string NormalizeName(string input) => string.IsNullOrWhiteSpace(input) ? string.Empty : string.Join(" ", input.Trim().ToUpper().Split(' ', StringSplitOptions.RemoveEmptyEntries));
            string dbNameNormalized = NormalizeName(fetchedInfo.customer_name ?? "");
            string reqNameNormalized = NormalizeName(customer.full_name ?? "");
            string dbContactTrimmed = (fetchedInfo.contactNo ?? "").Trim();
            string reqContactTrimmed = (customer.contact_no ?? "").Trim();

            if (dbNameNormalized != reqNameNormalized || dbContactTrimmed != reqContactTrimmed)
            {
                _logger.Warn($"Customer mismatch for ref '{customer.reference_no}' in {serviceName}. DB: {dbNameNormalized}/{dbContactTrimmed}, Req: {reqNameNormalized}/{reqContactTrimmed}");
                return new Response
                {
                    code = 400,
                    message = $"Provided customer details do not match {type} transaction record.",
                    data = null
                };
            }

            // 🔹 Insert into entry_count and check threshold
            var thresholds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                {
                    { "MCASH", 5 },
                    { "ELOAD", 5 },
                    { "BILLS PAYMENT", 2 }
                };

            int requiredCount = thresholds.ContainsKey(serviceName) ? thresholds[serviceName] : 1;

            raffleCon.Execute(@"
                INSERT INTO entry_count (mobile_number, transaction_code, full_name, amount, service_name, transaction_date)
                VALUES (@MobileNumber, @TransactionCode, @FullName, @Amount, @ServiceName, @TransactionDate)",
                new
                {
                    MobileNumber = customer.contact_no,
                    TransactionCode = customer.reference_no,
                    FullName = customer.full_name,
                    Amount = customer.amount,
                    ServiceName = serviceName,
                    TransactionDate = customer.transaction_date
                });

            int submittedCount = raffleCon.QuerySingle<int>(@"
                SELECT COUNT(DISTINCT transaction_code)
                FROM entry_count
                WHERE mobile_number = @MobileNumber
                  AND service_name = @ServiceName",
                new { MobileNumber = customer.contact_no, ServiceName = serviceName });

            if (submittedCount < requiredCount)
                throw new RaffleEntryNotReadyException(
                    $"You have submitted {submittedCount}/{requiredCount} {serviceName} transactions. Submit {requiredCount - submittedCount} more to earn a raffle entry."
                );

            // Threshold reached → clear temp
            raffleCon.Execute(@"
                DELETE FROM entry_count
                WHERE mobile_number = @MobileNumber
                  AND service_name = @ServiceName;",
                new { MobileNumber = customer.contact_no, ServiceName = serviceName });

            return fetchedInfo;
        }

    }




}

