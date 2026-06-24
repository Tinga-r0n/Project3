using Dapper;
using log4net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Transactions;

namespace RaffleWebApi.Controllers.RaffleRegistrationEntry
{
    public class RegMilyonaryoController : Controller
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(RegMilyonaryoController));
        private readonly IConfiguration _config;

        string kpxtableWU = Connection.Instance.kpxtableWU;
        string dbNamed = SystemConfig.Instance.Wallet_GTU_Table;
        string dbName = Connection.Instance.WesternUnion_DB;
        string loansDBname = Connection.Instance.loansDB;


        public RegMilyonaryoController(IConfiguration config)
        {
            _config = config;
        }

        [HttpPost("api/v1/RegMilyonaryoEntry")]
        public IActionResult Register([FromBody] raffleEntry customer)
        {
            _logger.Info("Starting RegisterEntry process...");

            string type = customer.transaction_type?.ToUpper();
            string serviceName = customer.service_name;
            DateTime trxDate = DateTime.Parse(customer.transaction_date.ToString());
            string trxDateStr = trxDate.ToString("yyyy-MM-dd");
            string NormalizeName(string input) =>
                string.IsNullOrWhiteSpace(input)
                    ? string.Empty
                    : string.Join(" ", input.Trim().ToUpper().Split(' ', StringSplitOptions.RemoveEmptyEntries));

            dynamic fetchedInfo = null;
            var excludedServices = new[] { "QCL", "ML LOANS", "MCASH", "ML POS", "BILLS PAYMENT", "INSURANCE", "ELOAD", "DOMESTIC" };


            try
            {
                // 1. KPX
                if (!excludedServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryKPXReferenceCheck(customer, type, out string kpxError);
                    if (kpxError != null) return ErrorResponse(404, kpxError);

            
                    // Amount validation
                    string partner = (fetchedInfo.partnerName ?? "").Trim().ToUpper();
                    if (!string.IsNullOrEmpty(partner))
                    {
                        string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                        decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                        if (customer.amount != dbAmount)
                        {
                            _logger.Warn($"Amount mismatch for customer. Entered: {customer.amount}, DB: {dbAmount}");
                            return ErrorResponse(400, $"The entered amount does not match our records." +
                                                      $"Please enter the right principal amount.");
                        }
                    }
                    if (type == "SENDOUT" || type == "PAYOUT")
                    {
                        bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                        bool contactMatch = string.Equals(
                            (fetchedInfo.contactNo ?? "").Trim(),
                            (customer.contact_no ?? "").Trim(),
                            StringComparison.OrdinalIgnoreCase
                        );

                        string whoToProvide = type == "PAYOUT" ? "receiver" : "sender";

                        // 🔹 Separate check for name mismatch
                        if (!nameMatch)
                        {
                            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                            return ErrorResponse(400,
                                $"The provided {whoToProvide} name does not match the transaction record. " +
                                $"Please provide the correct {whoToProvide} name.");
                        }

                        // 🔹 Separate check for contact mismatch
                        if (!contactMatch)
                        {
                            _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                            return ErrorResponse(400,
                                $"The provided contact number does not match the transaction record. " +
                                $"Please provide the correct {whoToProvide} contact number.");
                        }

                    }
                }
                // 2. DOMESTIC
                else if (string.Equals(serviceName, "DOMESTIC", StringComparison.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryDomesticReferenceCheck(customer, type, out string domError);
                    if (domError != null) return ErrorResponse(404, domError);

                    string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                    decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                    if (customer.amount != dbAmount)
                        return ErrorResponse(400, $"The entered amount does not match our records." +
                                                  $"Please enter the right principal amount.");

                    if (type == "SENDOUT")
                    {
                        bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                        bool contactMatch = string.Equals(
                            (fetchedInfo.contactNo ?? "").Trim(),
                            (customer.contact_no ?? "").Trim(),
                            StringComparison.OrdinalIgnoreCase
                        );


                        // 🔹 Separate check for name mismatch
                        if (!nameMatch)
                        {
                            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                            return ErrorResponse(400,
                                $"The provided name does not match the transaction record. " +
                                $"Please provide the correct name.");
                        }

                        // 🔹 Separate check for contact mismatch
                        if (!contactMatch)
                        {
                            _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                            return ErrorResponse(400,
                                $"The provided contact number does not match the transaction record. " +
                                $"Please provide the correct contact number.");
                        }

                    }
                }
                // 3. QCL
                else if (string.Equals(serviceName, "QCL", StringComparison.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryQCLReferenceCheck(customer, type, out string qclError);
                    if (qclError != null) return ErrorResponse(404, qclError);             
                    string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                    decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                    if (customer.amount != dbAmount)
                        return ErrorResponse(400, "The entered amount does not match our records.");

                    if (type == "PRENDA" || type == "REMATADO" || type == "LUKAT" || type == "RENEW" || type == "RENEWAL ANYWHERE")
                    {
                        bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                        bool contactMatch = string.Equals(
                            (fetchedInfo.contactNo ?? "").Trim(),
                            (customer.contact_no ?? "").Trim(),
                            StringComparison.OrdinalIgnoreCase
                        );


                        // 🔹 Separate check for name mismatch
                        if (!nameMatch)
                        {
                            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                            return ErrorResponse(400,
                                $"The provided name does not match the transaction record. " +
                                $"Please provide the correct name.");
                        }

                        // 🔹 Separate check for contact mismatch
                        if (!contactMatch)
                        {
                            _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                            return ErrorResponse(400,
                                $"The provided contact number does not match the transaction record. " +
                                $"Please provide the correct contact number.");
                        }

                    }
                }
                // 4. ML POS
                else if (string.Equals(serviceName, "ML POS", StringComparison.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryPOSReferenceCheck(customer, type, out string posError);
                    if (posError != null) return ErrorResponse(404, posError);

                    string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                    decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                    if (customer.amount != dbAmount)
                        return ErrorResponse(400, "The entered amount does not match our records.");
                    if (customer.amount < 5000)
                        return ErrorResponse(400, "Amount must not be less than 5000 PHP equivalent.");

                    if (type == "OUTRIGHT SALE")
                    {

                        bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                        bool contactMatch = string.Equals(
                            (fetchedInfo.contactNo ?? "").Trim(),
                            (customer.contact_no ?? "").Trim(),
                            StringComparison.OrdinalIgnoreCase
                        );


                        // 🔹 Separate check for name mismatch
                        if (!nameMatch)
                        {
                            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                            return ErrorResponse(400,
                                $"The provided name does not match the transaction record. " +
                                $"Please provide the correct name.");
                        }

                        // 🔹 Separate check for contact mismatch
                        if (!contactMatch)
                        {
                            _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                            return ErrorResponse(400,
                                $"The provided contact number does not match the transaction record. " +
                                $"Please provide the correct contact number.");
                        }

                    }
                }
                // 5. INSURANCE
                else if (string.Equals(serviceName, "INSURANCE", StringComparison.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryInsuranceReferenceCheck(customer, type, out string insError);
                    if (insError != null) return ErrorResponse(404, insError);

                    decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                   
                        if (customer.amount != dbAmount)
                        {
                            _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Amount: {dbAmount}, Entered Amount: {customer.amount}, " +
                                         $"Customer: '{customer.full_name}' ({customer.contact_no})");

                            return ErrorResponse(400, "The entered amount does not match our records.");
                        }
                    bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                    bool contactMatch = string.Equals(
                        (fetchedInfo.contactNo ?? "").Trim(),
                        (customer.contact_no ?? "").Trim(),
                        StringComparison.OrdinalIgnoreCase
                    );


                    // 🔹 Separate check for name mismatch
                    if (!nameMatch)
                    {
                        _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                     $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                        return ErrorResponse(400,
                            $"The provided name does not match the transaction record. " +
                            $"Please provide the correct name.");
                    }

                    // 🔹 Separate check for contact mismatch
                    if (!contactMatch)
                    {
                        _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                     $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                        return ErrorResponse(400,
                            $"The provided contact number does not match the transaction record. " +
                            $"Please provide the correct contact number.");
                    }


                }
                // 6. ML LOANS
                else if (string.Equals(serviceName, "ML LOANS", StringComparison.OrdinalIgnoreCase))
                {
                    fetchedInfo = TryLoansReferenceCheck(customer, type, out string loanError);
                    if (loanError != null) return ErrorResponse(404, loanError);

                    string dbCurrency = (fetchedInfo.currency ?? "").ToUpper();
                    decimal dbAmount = fetchedInfo.principalAmount ?? 0;
                    if (customer.amount != dbAmount)
                        return ErrorResponse(400, "The entered amount does not match our records.");

                    if (type == "CAR LOAN" || type == "MOTOR LOAN" || type == "HOME LOAN" ||
                        type == "PENSIONERS LOAN" || type == "SALARY LOAN")
                    {
                        bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
                        bool contactMatch = string.Equals(
                            (fetchedInfo.contactNo ?? "").Trim(),
                            (customer.contact_no ?? "").Trim(),
                            StringComparison.OrdinalIgnoreCase
                        );


                        // 🔹 Separate check for name mismatch
                        if (!nameMatch)
                        {
                            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Name: '{fetchedInfo.customer_name}', Req Name: '{customer.full_name}'");

                            return ErrorResponse(400,
                                $"The provided name does not match the transaction record. " +
                                $"Please provide the correct name.");
                        }

                        // 🔹 Separate check for contact mismatch
                        if (!contactMatch)
                        {
                            _logger.Warn($"Customer contact mismatch for reference '{customer.reference_no}'. " +
                                         $"DB Contact: '{fetchedInfo.contactNo}', Req Contact: '{customer.contact_no}'");

                            return ErrorResponse(400,
                                $"The provided contact number does not match the transaction record. " +
                                $"Please provide the correct contact number.");
                        }

                    }
                }
                // 7. MCASH/ELOAD/BILLS PAYMENT
                else if (serviceName.Equals("MCASH", StringComparison.OrdinalIgnoreCase) ||
               serviceName.Equals("ELOAD", StringComparison.OrdinalIgnoreCase) ||
               serviceName.Equals("BILLS PAYMENT", StringComparison.OrdinalIgnoreCase))
                {

                    try
                    {
                         fetchedInfo = ValidateWalletOrBills(dbName, customer, type, serviceName, "REGULAR");

                        if (fetchedInfo == null)
                        {
                            return Ok(new Response
                            {
                                code = 404,
                                message = $"Transaction with reference '{customer.reference_no}' not found or not eligible.",
                                data = null
                            });
                        }

                        if (fetchedInfo is string errorMsg)
                        {
                            return Ok(new Response
                            {
                                code = 400,
                                message = errorMsg,
                                data = null
                            });
                        }

                        // continue your raffle logic here...
                    }
                    catch (RaffleEntryNotReadyException rex)
                    {
                        _logger.Warn($"Raffle entry threshold not yet reached for {serviceName}.", rex);
                        return Ok(new Response
                        {
                            code = 202,
                            message = rex.Message,
                            data = null
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.Error($"Unhandled error in {serviceName}: {ex.Message}", ex);
                        return ErrorResponse(500, "Unexpected server error occurred while validating your transaction.");
                    }
                }

                // Raffle entry count logic
                int raffleEntries = 2;
                string[] singleEntryServices = { "ELOAD", "MCASH", "BILLS PAYMENT", "ML LOANS", "ML POS", "INSURANCE" };
                if (singleEntryServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase))
                    raffleEntries = 1;
                if (string.Equals(serviceName, "QCL", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(type, "LUKAT", StringComparison.OrdinalIgnoreCase))
                {
                    raffleEntries = 1;
                }
                if (string.Equals(serviceName, "QCL", StringComparison.OrdinalIgnoreCase) &&
                    (string.Equals(type, "PRENDA", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(type, "RENEW", StringComparison.OrdinalIgnoreCase)))
                    raffleEntries = 3;
                else if (excludedServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase) &&
                         string.Equals(type, "SENDOUT", StringComparison.OrdinalIgnoreCase) &&
                         string.Equals(serviceName, "DOMESTIC", StringComparison.OrdinalIgnoreCase))
                    raffleEntries = 2;

                // Insert raffle entry
                if (fetchedInfo is OkObjectResult)
                {
                    _logger.Error("Unexpected MVC response object passed to TryInsertRaffleEntries.");
                    return ErrorResponse(500, "Unexpected validation object type.");
                }

                bool insertOk = TryInsertRaffleEntries(customer, fetchedInfo, raffleEntries, out string insertError);
                if (!insertOk) return ErrorResponse(400, insertError);
                string entryWord = raffleEntries == 1 ? "entry" : "entries";
                string serviceLabel = type != "DEFAULT" ? $"{serviceName} {type}" : serviceName;
                return Ok(new Response
                {
                    code = 200,
                    message = $"Thank you! Your {serviceLabel} transaction has been successfully registered. You’ve earned {raffleEntries} raffle {entryWord}.",
                    data = null
                });
            }
            catch (Exception ex)
            {
                _logger.Error("Unhandled error during RegisterEntry process.", ex);
                return ErrorResponse(500, "Unexpected error occurred. Please contact support if the issue persists.");
            }
        }

        // --- Helper Methods ---

        private IActionResult ErrorResponse(int code, string message)
        {
            return Ok(new Response { code = code, message = message, data = null });
        }

        private dynamic TryKPXReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;

            try
            {
                using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);
                kpxCon.Open();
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
                COALESCE(
                    NULLIF(pt.sender_full_name, ''), 
                    CONCAT_WS(' ', pt.sender_first_name, pt.sender_middle_name, pt.sender_last_name)
                ) AS sender_full_name,
                CONCAT_WS(' ', pt.receiver_first_name, pt.receiver_middle_name, pt.receiver_last_name) AS receiver_full_name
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
                    _logger.Error($"Reference '{customer.reference_no}' is not found in the transaction record.");
                    error = $"Reference '{customer.reference_no}' is not found in the transaction record.";
                    return null;
                }

                // Decide which customer_name to use based on transaction type
                if (type == "PAYOUT")
                {
                    fetchedInfo.customer_name = fetchedInfo.receiver_full_name;
                }
                else if (type == "SENDOUT")
                {
                    fetchedInfo.customer_name = fetchedInfo.sender_full_name;
                }
                else
                {
                    fetchedInfo.customer_name = null;
                }

                return fetchedInfo;
            }
            catch (Exception ex)
            {
                error = $"KPX DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }


        private dynamic TryDomesticReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;
            try
            {
                using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);
                kpxCon.Open();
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
                            AND pt.sendout_date >= DATE(@TransactionDate)
                            AND pt.sendout_date < DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                            LIMIT 1;";

                fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(baseQuery, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionType = type,
                    TransactionDate = customer.transaction_date
                });
                if (fetchedInfo == null)
                {
                    _logger.Error($"Reference '{customer.reference_no}' is not found in the transaction record.");
                    error = $"Reference '{customer.reference_no}' is not found in the transaction record.";
                    return null;
                }

                return fetchedInfo;
            }
            catch (Exception ex)
            {
                error = $"DOMESTIC DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }

        private dynamic TryQCLReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;
            try
            {
                using var qclCon = new MySqlConnection(Connection.Instance.QCLConnection);
                qclCon.Open();
                _logger.Info("Running QCL reference check...");

                // 🔹 Determine which amount column to use
                string principalColumn = type switch
                {
                    "LUKAT" => "ROUND(p.lukat_paid, 2)",
                    "RENEW" => "ROUND(p.renew_paid, 2)",
                    _ => "ROUND(p.loan_value, 2)"
                };

                string baseQuery = $@"
                SELECT DISTINCT 
                   CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
                    p.contact_number AS contactNo,
                    'PHP' AS currency,
                    'QCL' AS serviceName,
                    {principalColumn} AS principalAmount,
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
                    WHERE p.ptn_number = @ReferenceNo";

                // 🔹 Transaction type filter
                string TransTypeQCL = type switch
                {
                    "PRENDA" => @"
                AND p.granted_date >= DATE(@TransactionDate)
                AND p.granted_date < DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                AND p.status <> 'UNPOSTED' AND p.prenda_transaction_type = @TransactionType",

                    "REMATADO" => @"
                AND p.pull_out_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                AND p.pull_out_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                AND p.pull_out_date IS NOT NULL
                AND p.status <> 'UNPOSTED' AND p.prenda_transaction_type = @TransactionType",

                    "LUKAT" => @"
                AND p.lukat_date_paid >= DATE(@TransactionDate)
                AND p.lukat_date_paid < DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                AND p.status <> 'UNPOSTED'",

                    "RENEW" => @"
                AND p.renew_date_paid >= DATE(@TransactionDate)
                AND p.renew_date_paid < DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                AND p.status <> 'UNPOSTED'",

                    "RENEWAL ANYWHERE" => @"
                AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                AND p.employee_renewal_anywhere IS NOT NULL
                AND p.status <> 'UNPOSTED' AND p.prenda_transaction_type = @TransactionType",

                    _ => @"
                AND p.transaction_date >= DATE_FORMAT(@TransactionDate, '%Y-%m-01')
                AND p.transaction_date < DATE_ADD(LAST_DAY(@TransactionDate), INTERVAL 1 DAY)
                AND p.status <> 'UNPOSTED' AND p.prenda_transaction_type = @TransactionType"
                };

                string qclQuery = $"{baseQuery} {TransTypeQCL} LIMIT 1;";

                fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(qclQuery, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionType = type,
                    TransactionDate = customer.transaction_date
                });

                if (fetchedInfo == null)
                {
                    error = $"Reference '{customer.reference_no}' is not found in the transaction record.";
                    return null;
                }

                return fetchedInfo;
            }
            catch (Exception ex)
            {
                error = $"QCL DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }


        private dynamic TryPOSReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;
            try
            {
                using var qclCon = new MySqlConnection(Connection.Instance.QCLConnection);
                qclCon.Open();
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
                                        AND p.customer_name RLIKE @CustomerName
                                        AND p.status = 'OPEN' 
                                        AND p.transaction_date BETWEEN DATE(@TransactionDate) 
                                                               AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)LIMIT 1;";

                fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(baseQuery, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    CustomerName = customer.full_name?.Trim(),
                    TransactionType = type,
                    TransactionDate = customer.transaction_date
                });
                if (fetchedInfo == null)
                {
                    _logger.Error($"Reference '{customer.reference_no}' is not found in the transaction record.");
                    error = $"Reference '{customer.reference_no}' is not found in the transaction record.";
                    return null;
                }

                return fetchedInfo;
            }
            catch (Exception ex)
            {
                error = $"POS DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }

        private dynamic TryInsuranceReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;
            try
            {
                using var qclCon = new MySqlConnection(Connection.Instance.QCLConnection);
                qclCon.Open();
                _logger.Info("Running INSURANCE reference check...");

                string insuranceQuery = string.Empty;


                if (string.Equals(type, "PHILLIFE", StringComparison.OrdinalIgnoreCase))
                {
                    insuranceQuery = @"
                                            SELECT DISTINCT 
                                              p.policy_number AS ref_no,
                                              p.transaction_date AS transaction_date,
                                              'PHILLIFE' AS transaction_Type,
                                               CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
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
                                              AND p.policy_number = @ReferenceNo
                                              AND p.transaction_date BETWEEN DATE(@TransactionDate) 
                                                                        AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                            LIMIT 1;";
                }
                else if (string.Equals(type, "MEDICARE", StringComparison.OrdinalIgnoreCase))
                {
                    insuranceQuery = @"
                                            SELECT DISTINCT 
                                              p.transaction_number AS ref_no,
                                              p.transaction_date AS transaction_date,
                                              'MEDICARE' AS transaction_Type,
                                               CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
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
                                              AND p.transaction_number = @ReferenceNo
                                              AND p.transaction_date BETWEEN DATE(@TransactionDate) 
                                              AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                            LIMIT 1;";



                }
                //else if (string.Equals(type, "PERSONAL ACCIDENTS", StringComparison.OrdinalIgnoreCase))
                //{
                //    string provider = customer.provider?.Trim().ToUpper();

                //    if (provider == "MAAGAP")


                //    {


                //        string existsQuery = @"
                //                            SELECT COUNT(*) FROM ml_jewellers_sequelize.personal_accidents AS p
                //                            WHERE p.status = 'ACTIVE'
                //                              AND p.reference_number = @ReferenceNo
                //                              AND p.insurance_provider = @Provider
                //                              AND p.transaction_date BETWEEN CONCAT(DATE(@TransactionDate), ' 00:00:00')
                //                                                   AND CONCAT(DATE(@TransactionDate), ' 23:59:59')

                //                                    LIMIT 1;";

                //        int refExists = qclCon.ExecuteScalar<int>(existsQuery, new
                //        {
                //            ReferenceNo = customer.reference_no?.Trim(),
                //            TransactionDate = customer.transaction_date,
                //            Provider = provider
                //        });
                //        if (refExists == 0)
                //        {
                //            _logger.Error($"Reference '{customer.reference_no}' not found for provider '{provider}'.");
                //            error = $"The reference number '{customer.reference_no}' for provider '{provider}' was not found in our records.";
                //            return null;
                //        }


                //        string nameMatchQuery = @"
                //                           SELECT DISTINCT 
                //                               p.reference_number AS ref_no,
                //                               p.transaction_date AS transaction_date,
                //                               'PERSONAL ACCIDENTS' AS transaction_Type,
                //                               CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
                //                               p.contact_number AS contactNo,
                //                               'PHP' AS currency,
                //                               'INSURANCE' AS serviceName,
                //                               ROUND(p.total_amount, 2) AS principalAmount,
                //                               b.branch_name AS branch_name,
                //                               z.name AS zone_name,
                //                               r.name AS region_name,
                //                               a.name AS area_name,
                //                               p.kpx_branch_id AS branch_id
                //                           FROM ml_jewellers_sequelize.personal_accident_records AS par
                //                           INNER JOIN ml_jewellers_sequelize.personal_accidents AS p 
                //                               ON par.personal_accident_id = p.id
                //                           LEFT JOIN ml_jewellers_sequelize.branches AS b 
                //                               ON p.kpx_branch_id = b.kpx_branch_id
                //                           LEFT JOIN ml_jewellers_sequelize.areas AS a 
                //                               ON b.kpx_area_id = a.kpx_area_id
                //                           LEFT JOIN ml_jewellers_sequelize.regions AS r 
                //                               ON a.kpx_region_id = r.kpx_region_id
                //                           LEFT JOIN ml_jewellers_sequelize.zones AS z 
                //                               ON r.kpx_zone_id = z.kpx_zone_id
                //                           WHERE p.status = 'ACTIVE'
                //                             AND p.reference_number = @ReferenceNo
                //                             AND p.insurance_provider = @Provider
                //                             AND (
                //                                  (CONCAT_WS(' ', p.first_name, p.last_name) RLIKE @NamePattern)
                //                                  OR (CONCAT_WS(' ', p.last_name, p.first_name) RLIKE @NamePattern)
                //                              )

                //                             AND p.transaction_date BETWEEN DATE(@TransactionDate)
                //                                                        AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                //                           LIMIT 1;";

                //        var word = customer.full_name?
                //       .Trim()
                //       .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                //       .Select(w => Regex.Escape(w))
                //       .ToArray();

                //        string namePattern = word != null && word.Length >= 2
                //            ? $"{word[0]}.*{word[1]}|{word[1]}.*{word[0]}"  
                //            : (word?.FirstOrDefault() ?? "");

                //        var nameMatch = qclCon.QueryFirstOrDefault<dynamic>(nameMatchQuery, new
                //        {
                //            ReferenceNo = customer.reference_no?.Trim(),
                //            TransactionDate = customer.transaction_date,
                //            Provider = provider,
                //            NamePattern = namePattern
                //        });


                //        if (nameMatch == null)
                //        {
                //            _logger.Warn($"Customer name mismatch for reference '{customer.reference_no}'. " +
                //                         $"DB Name:'{nameMatch.customer_name}', Req Name: '{customer.full_name}'");

                //            error = "Please provide the correct customer fistname, middlename, and lastname for verification.";
                //            return null;
                //        }

                //        // ✅ If both reference exists and name matches
                //        fetchedInfo = nameMatch;
                //        return fetchedInfo;


                //    }
                //    else if (provider == "MALAYAN")
                //    {
                //        insuranceQuery = @"
                //                                    SELECT DISTINCT 
                //                                        p.reference_number AS ref_no,
                //                                        p.transaction_date AS transaction_date,
                //                                        'PERSONAL ACCIDENTS' AS transaction_Type,
                //                                        CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
                //                                        p.contact_number AS contactNo,
                //                                        'PHP' AS currency,
                //                                        'INSURANCE' AS serviceName,
                //                                        ROUND(p.total_amount, 2) AS principalAmount,
                //                                        b.branch_name AS branch_name,
                //                                        z.name AS zone_name,
                //                                        r.name AS region_name,
                //                                        a.name AS area_name,
                //                                        p.kpx_branch_id AS branch_id
                //                                    FROM ml_jewellers_sequelize.personal_accident_records AS par
                //                                    INNER JOIN ml_jewellers_sequelize.personal_accidents AS p 
                //                                        ON par.personal_accident_id = p.id
                //                                    LEFT JOIN ml_jewellers_sequelize.branches AS b 
                //                                        ON p.kpx_branch_id = b.kpx_branch_id
                //                                    LEFT JOIN ml_jewellers_sequelize.areas AS a 
                //                                        ON b.kpx_area_id = a.kpx_area_id
                //                                    LEFT JOIN ml_jewellers_sequelize.regions AS r 
                //                                        ON a.kpx_region_id = r.kpx_region_id
                //                                    LEFT JOIN ml_jewellers_sequelize.zones AS z 
                //                                        ON r.kpx_zone_id = z.kpx_zone_id
                //                                    WHERE p.status = 'ACTIVE'
                //                                      AND par.coi_number = @ReferenceNo
                //                                      AND p.insurance_provider = 'Malayan'
                //                                      AND par.createdAt BETWEEN DATE(@TransactionDate) 
                //                                                            AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                //                                    LIMIT 1;";
                //    }
                //    else if (provider == "PARAMOUNT")
                //    {
                //        insuranceQuery = @"
                //                                    SELECT DISTINCT 
                //                                        p.reference_number AS ref_no,
                //                                        p.transaction_date AS transaction_date,
                //                                        'PERSONAL ACCIDENTS' AS transaction_Type,
                //                                        CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
                //                                        p.contact_number AS contactNo,
                //                                        'PHP' AS currency,
                //                                        'INSURANCE' AS serviceName,
                //                                        ROUND(p.total_amount, 2) AS principalAmount,
                //                                        b.branch_name AS branch_name,
                //                                        z.name AS zone_name,
                //                                        r.name AS region_name,
                //                                        a.name AS area_name,
                //                                        p.kpx_branch_id AS branch_id
                //                                    FROM ml_jewellers_sequelize.personal_accident_records AS par
                //                                    INNER JOIN ml_jewellers_sequelize.personal_accidents AS p 
                //                                        ON par.personal_accident_id = p.id
                //                                    LEFT JOIN ml_jewellers_sequelize.branches AS b 
                //                                        ON p.kpx_branch_id = b.kpx_branch_id
                //                                    LEFT JOIN ml_jewellers_sequelize.areas AS a 
                //                                        ON b.kpx_area_id = a.kpx_area_id
                //                                    LEFT JOIN ml_jewellers_sequelize.regions AS r 
                //                                        ON a.kpx_region_id = r.kpx_region_id
                //                                    LEFT JOIN ml_jewellers_sequelize.zones AS z 
                //                                        ON r.kpx_zone_id = z.kpx_zone_id
                //                                    WHERE p.status = 'ACTIVE'
                //                                      AND par.coi_number = @ReferenceNo
                //                                      AND p.insurance_provider = 'Paramount'
                //                                      AND par.createdAt BETWEEN DATE(@TransactionDate) 
                //                                                            AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                //                                    LIMIT 1;";

                //    }
                else if (string.Equals(type, "PERSONAL ACCIDENTS", StringComparison.OrdinalIgnoreCase))
                {
                    insuranceQuery = @"
                                        SELECT DISTINCT 
                                          p.reference_number AS ref_no,
                                          p.transaction_date AS transaction_date,
                                          'PERSONAL ACCIDENTS' AS transaction_Type,
                                          CONCAT_WS(' ', p.first_name, p.middle_name, p.last_name) AS customer_name,
                                          p.contact_number AS contactNo,
                                          'PHP' AS currency,
                                          'INSURANCE' AS serviceName,
                                          ROUND(p.total_amount, 2) AS principalAmount,
                                          b.branch_name AS branch_name,
                                          z.name AS zone_name,
                                          r.name AS region_name,
                                          a.name AS area_name,
                                          p.kpx_branch_id AS branch_id
                                       FROM ml_jewellers_sequelize.personal_accident_records AS par
                                        INNER JOIN ml_jewellers_sequelize.personal_accidents AS p 
                                          ON par.personal_accident_id = p.id
                                        LEFT JOIN ml_jewellers_sequelize.branches AS b 
                                          ON p.kpx_branch_id = b.kpx_branch_id
                                        LEFT JOIN ml_jewellers_sequelize.areas AS a 
                                          ON b.kpx_area_id = a.kpx_area_id
                                        LEFT JOIN ml_jewellers_sequelize.regions AS r 
                                          ON a.kpx_region_id = r.kpx_region_id
                                        LEFT JOIN ml_jewellers_sequelize.zones AS z 
                                          ON r.kpx_zone_id = z.kpx_zone_id
                                        WHERE p.status = 'ACTIVE'
                                          AND par.coi_number = @ReferenceNo
                                          AND par.createdAt BETWEEN DATE(@TransactionDate) 
                                                                    AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                        LIMIT 1;";
                }
                else
                {
                    _logger.Warn($"Unknown Insurance type '{type}'");
                    return Ok(new Response { code = 400, message = $"Unsupported Insurance type '{type}'", data = null });
                }


                    fetchedInfo = qclCon.QueryFirstOrDefault<dynamic>(insuranceQuery, new
                    {
                        ReferenceNo = customer.reference_no?.Trim(),
                        TransactionDate = customer.transaction_date
                    });


                    if (fetchedInfo == null)
                    {
                    _logger.Error($"Reference '{customer.reference_no}' is not found in the transaction record.");
                    error = $"The reference number '{customer.reference_no}' you entered does not match our records. Please verify and try again.";
                    return null;
                    }
                

                    return fetchedInfo;
                }


            
            
            catch (Exception ex)
            {
                error = $"INSURANCE DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }

        private dynamic TryLoansReferenceCheck(raffleEntry customer, string type, out string error)
        {
            dynamic fetchedInfo = null;
            error = null;
            try
            {
                using var loansCon = new MySqlConnection(Connection.Instance.LoansConnection);
                loansCon.Open();
                _logger.Info($"Running ML LOANS reference check...on {loansDBname} ");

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
                                        ROUND(ls.paid_amount, 2) AS principalAmount,
                                        'PHP' AS currency,
                                        b.branch_name,
                                        a.name AS area_name,
                                        r.name AS region_name,
                                        z.name AS zone_name,
                                        t.p_branch_id AS branch_id,
                                        lt.loan_type_name AS transactionType,
                                        'ML LOANS' AS serviceName,
                                        ls.paid_date AS paid_date,
                                        ls.payment_ref_num AS payment_ref_num,
                                        t.ref_num AS ref_no
                                    FROM {loansDBname}.transactions AS t
                                    LEFT JOIN {loansDBname}.branches AS b ON t.p_branch_id = b.kpx_branch_id
                                    LEFT JOIN {loansDBname}.areas AS a ON b.kpx_area_id = a.kpx_area_id
                                    LEFT JOIN {loansDBname}.regions AS r ON a.kpx_region_id = r.kpx_region_id
                                    LEFT JOIN {loansDBname}.zones AS z ON r.kpx_zone_id = z.kpx_zone_id
                                    LEFT JOIN {loansDBname}.loan_types AS lt ON t.transaction_sub_type = lt.id
                                    LEFT JOIN {loansDBname}.loan_schedules AS ls ON t.id = ls.transaction_id
                                    WHERE  ls.payment_ref_num = @ReferenceNo
                                      AND t.transaction_sub_type IN ({ids})
                                      AND t.status = 'DISBURSED'
                                      AND ls.paid_date BETWEEN DATE(@TransactionDate) 
                                                               AND DATE_ADD(@TransactionDate, INTERVAL 1 DAY)
                                    LIMIT 1;";

                fetchedInfo = loansCon.QueryFirstOrDefault<dynamic>(checkLoansReferenceQuery, new
                {
                    ReferenceNo = customer.reference_no?.Trim(),
                    TransactionDate = customer.transaction_date
                });
                if (fetchedInfo == null)
                {
                    _logger.Error($"Reference '{customer.reference_no}' is not found in the transaction record.");
                    error = $"Reference '{customer.reference_no}' is not found in the transaction record.";
                    return null;
                }

                return fetchedInfo;
            }
            catch (Exception ex)
            {
                error = $"LOANS DB error: {ex.Message}";
                _logger.Error(error, ex);
                return null;
            }
        }

        private dynamic ValidateWalletOrBills(string dbName, raffleEntry customer, string type, string serviceName, string campaignId)
        {
            using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
            using var kpxCon = new MySqlConnection(Connection.Instance.KPXConnection);
            raffleCon.Open();
            kpxCon.Open();

            dynamic fetchedInfo = null;

            // --- Query Selection ---
            string query = serviceName.ToUpper() switch
            {
                            "MCASH" => $@"
                        SELECT 
                            mt.mobile_number AS contactNo,
                            ROUND((mt.amount / 100000), 2) AS principalAmount,
                            CONCAT_WS(' ', mt.first_name, mt.middle_name, mt.last_name) AS customer_name,
                            'MCASH' AS serviceName,
                            'PHP' AS currency
                        FROM {dbName}.mlweb_topup AS mt
                        WHERE mt.transaction_code = @ReferenceNo
                          AND mt.payment_status = 'PAID'
                          AND mt.top_up_status = 'COMPLETE'
                          AND mt.transaction_date BETWEEN DATE(@TransactionDate) 
                          AND DATE_ADD(DATE(@TransactionDate), INTERVAL 1 DAY)
                        LIMIT 1;",

                            "ELOAD" => $@"
                        SELECT 
                            mb.name AS branch_name,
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
                          AND pt.transaction_date BETWEEN DATE(@TransactionDate)
                          AND DATE_ADD(DATE(@TransactionDate), INTERVAL 1 DAY)
                        LIMIT 1;",

                            "BILLS PAYMENT" => $@"
                        SELECT 
                            mb.name AS branch_name,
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
                        LEFT JOIN {dbName}.branch mb ON mb.branch_id = pt.branch_id
                        LEFT JOIN {dbName}.area ma ON ma.area_id = mb.area_id
                        LEFT JOIN {dbName}.region mr ON mr.region_id = ma.region_id
                        LEFT JOIN {dbName}.zone mz ON mz.zone_id = mr.zone_id
                        WHERE pt.reference_number = @ReferenceNo
                          AND pt.status = 'POSTED'
                          AND pt.date BETWEEN DATE(@TransactionDate)
                          AND DATE_ADD(DATE(@TransactionDate), INTERVAL 1 DAY)
                        LIMIT 1;",
                            _ => null
                        };

            if (string.IsNullOrEmpty(query))
            {
                _logger.Warn($"Unsupported service name '{serviceName}' in ValidateWalletOrBills.");
                return $"Unsupported service name '{serviceName}'.";
            }

            // --- Fetch Record ---
            fetchedInfo = kpxCon.QueryFirstOrDefault<dynamic>(query, new
            {
                ReferenceNo = customer.reference_no?.Trim(),
                TransactionDate = customer.transaction_date
            });

            if (fetchedInfo == null)
            {
                _logger.Warn($"Reference '{customer.reference_no}' not found for {serviceName}.");
                return null;
            }

            // --- Validate Amount ---
            decimal dbAmount = fetchedInfo.principalAmount ?? 0;
            if (customer.amount != dbAmount)
            {
                _logger.Warn($"Amount mismatch for reference '{customer.reference_no}'. Expected: {dbAmount}");
                return $"Amount mismatch. Expected: {dbAmount}.";
            }

            // --- Validate Name & Contact ---
            bool nameMatch = IsNameMatch(fetchedInfo.customer_name ?? "", customer.full_name ?? "");
            bool contactMatch = string.Equals(
                (fetchedInfo.contactNo ?? "").Trim(),
                (customer.contact_no ?? "").Trim(),
                StringComparison.OrdinalIgnoreCase
            );

            if (!nameMatch)
                return "Customer name does not match the transaction record.";
            if (!contactMatch)
                return "Contact number does not match the transaction record.";

            // --- Threshold Validation (same logic you had) ---
            //var thresholds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            //        {
            //            { "MCASH", 5 },
            //            { "ELOAD", 5 },
            //            { "BILLS PAYMENT", 2 }
            //        };

            //int requiredCount = thresholds.ContainsKey(serviceName) ? thresholds[serviceName] : 1;
            int requiredCount = raffleCon.QueryFirstOrDefault<int>(@"
        SELECT required_count 
        FROM raffle_thresholds 
        WHERE service_name = @ServiceName 
          AND campaign_id = @CampaignId;",
        new { ServiceName = serviceName, CampaignId = campaignId });

            // Fallback if not configured in DB
            if (requiredCount == 0)
            {
                requiredCount = 1;
            }

            bool exists = raffleCon.ExecuteScalar<int>(@"
                    SELECT COUNT(*)
                    FROM entry_count
                    WHERE transaction_code = @TransactionCode
                      AND service_name = @ServiceName;",
                new { TransactionCode = customer.reference_no, ServiceName = serviceName }) > 0;

            if (!exists)
            {
                raffleCon.Execute(@"
                    INSERT INTO entry_count (mobile_number, transaction_code, full_name, amount, service_name, transaction_date)
                    VALUES (@MobileNumber, @TransactionCode, @FullName, @Amount, @ServiceName, @TransactionDate);",
                    new
                    {
                        MobileNumber = customer.contact_no,
                        TransactionCode = customer.reference_no,
                        FullName = customer.full_name,
                        Amount = customer.amount,
                        ServiceName = serviceName,
                        TransactionDate = customer.transaction_date
                    });
            }
            else
            {
                return $"Reference number '{customer.reference_no}' already exists.";
            }

            int submittedCount = raffleCon.QuerySingle<int>(@"
                    SELECT COUNT(DISTINCT transaction_code)
                    FROM entry_count
                    WHERE mobile_number = @MobileNumber
                      AND full_name = @FullName
                      AND service_name = @ServiceName
                      AND is_used = 0;",
                new { MobileNumber = customer.contact_no, FullName = customer.full_name, ServiceName = serviceName });

            if (submittedCount < requiredCount)
                throw new RaffleEntryNotReadyException(
                    $"You have submitted {submittedCount}/{requiredCount} {serviceName} transactions. Submit {requiredCount - submittedCount} more to earn a raffle entry."
                );

            // Mark entries as used
            raffleCon.Execute(@"
                    UPDATE entry_count ec
                    JOIN (
                        SELECT id
                        FROM entry_count
                        WHERE mobile_number = @MobileNumber
                          AND full_name = @FullName
                          AND service_name = @ServiceName
                          AND is_used = 0
                        ORDER BY transaction_date ASC
                        LIMIT @RequiredCount
                    ) t ON ec.id = t.id
                    SET ec.is_used = 1;",
                new { MobileNumber = customer.contact_no, FullName = customer.full_name, ServiceName = serviceName, RequiredCount = requiredCount });

            return fetchedInfo;
        }


        private bool TryInsertRaffleEntries(raffleEntry customer, dynamic fetchedInfo, int raffleEntries, out string error)
        {
            error = null;
            try
            {
                using var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection);
                raffleCon.Open();
                using var transaction = raffleCon.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);

                uint BranchID = fetchedInfo?.branch_id != null ? (uint)fetchedInfo.branch_id : 0;

                for (int i = 0; i < raffleEntries; i++)
                {
                    string refNoToInsert = raffleEntries == 1
                        ? customer.reference_no
                        : $"{customer.reference_no}-{i + 1}";

                    string uniqueRefNo = refNoToInsert;
                    if (string.Equals(customer.service_name, "QCL", StringComparison.OrdinalIgnoreCase))
                    {
                        // Check if the same reference already exists for the same transaction type
                        var existingCount = raffleCon.ExecuteScalar<int>(
                                @"SELECT COUNT(*) 
                              FROM registered_entries 
                              WHERE reference_no = @RefNo 
                              AND transaction_type = @Type 
                              AND promo_type = @PromoType 
                              AND service_name = @ServiceName
                              AND DATE(transaction_date) = DATE(@TransDate)",
                                new
                                {
                                    RefNo = customer.reference_no,
                                    Type = customer.transaction_type,
                                    PromoType = customer.promo_type,
                                    ServiceName = customer.service_name,
                                    TransDate = customer.transaction_date
                                },
                                transaction);


                        if (existingCount > 0)
                        {
                            _logger.Warn($"TryInsertRaffleEntries:Reference number '{customer.reference_no}' already exists for {customer.transaction_type}.");
                            error = $"Reference number '{customer.reference_no}' already exists for {customer.transaction_type}.";
                            transaction.Rollback();
                            return false;
                        }

                        //var diffTypeCount = raffleCon.ExecuteScalar<int>(
                        //    @"SELECT COUNT(*) FROM registered_entries 
                        //      WHERE reference_no = @RefNo 
                        //      AND transaction_type <> @Type 
                        //      AND service_name = @ServiceName",
                        //    new { RefNo = customer.reference_no, Type = customer.transaction_type, ServiceName = customer.service_name },
                        //    transaction);

                        //if (diffTypeCount > 0)
                        //{
                        //    // Allowed, but keep same ref_no (no suffix)
                        //    uniqueRefNo = customer.reference_no;
                        //}
                    }

                    var result = raffleCon.Execute(
                        Queries.Instance.insert_milyonaryo_Entry,
                        new
                        {
                            fullName = customer.full_name.ToUpper(),
                            referenceNo = uniqueRefNo,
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
                        error = "Insert failed.";
                        return false;
                    }
                }

                transaction.Commit();
                return true;
            }
            catch (MySqlException mysqlEx) when (mysqlEx.Number == 1062)
            {
                _logger.Error($"Reference number '{customer.reference_no}' already exists.");
                error = $"Reference number '{customer.reference_no}' already exists.";
                return false;
            }
            catch (Exception ex)
            {
                error = $"Insert error: {ex.Message}";
                _logger.Error(error, ex);
                return false;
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

    }
}