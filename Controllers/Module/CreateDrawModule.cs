using Dapper;
using log4net;
using log4net.Config;
using Microsoft.AspNetCore.Mvc;
using MLRentalWebApp.RequestHandlers;
using MySql.Data.MySqlClient;
using MySqlX.XDevAPI.Common;
using MySqlX.XDevAPI.CRUD;
using Newtonsoft.Json;
using Org.BouncyCastle.Asn1;
using RaffleWebApi.Controllers;
using RaffleWebApi.Controllers.Milyonaryo;
using RaffleWebApi.Controllers.MLWallet;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System;
using System.Collections.Generic;
using System.Data;
using static RaffleWebApi.Controllers.CronJob.SyncService;

namespace RaffleWebApi.Controllers.Module
{
    [ApiController]
    public class CreateDrawModule : SecureModuleControllerBase
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(CreateDrawModule));
        string threshold = Connection.Instance.threshold;

        [HttpPost("api/v1/CreateDraw")]
        public async Task<IActionResult> Index([FromBody] CreateDraw createDraw)
        {
            XmlConfigurator.Configure(new FileInfo("log4net.config"));

            var json = JsonConvert.SerializeObject(createDraw);
            List<int> execution = new List<int>();
            List<DateOnly> listOfDates = new List<DateOnly>();
            SelectParams selectParams = new SelectParams();
            List<SelectedTransaction> listOfTransactions = new List<SelectedTransaction>();
            Response resp = new Response();


            selectParams.promoType = createDraw.promo_type;
            selectParams.serviceName = string.Join(",", createDraw.service_name);
            selectParams.isNational = createDraw.isNationalDraw ? 1 : 0;
            // Update your mapping logic like this:
            selectParams.areaProp = createDraw.hasSelectAreacode && createDraw.AreaProp != null
                ? createDraw.AreaProp.Select(a => new SelectParams.AreaProp { AreaName = a.AreaName }).ToList()
                : new List<SelectParams.AreaProp>();

            selectParams.regionProp = createDraw.hasSelectedRegion && createDraw.RegionProp != null
                ? createDraw.RegionProp.Select(r => new SelectParams.RegionProp { RegionName = r.RegionName }).ToList()
                : new List<SelectParams.RegionProp>();

            selectParams.zoneProp = createDraw.hasSelectedZone && createDraw.ZoneProp != null
        ? createDraw.ZoneProp.Select(z => new SelectParams.ZoneProp
        {
            // Convert the int? to string so it matches your Model definition
            ZoneCode = z.ZoneCode.ToString()
        }).ToList()
        : new List<SelectParams.ZoneProp>();

          

            selectParams.branchProp = createDraw.hasSelectedBranch && createDraw.BranchProp != null
                ? createDraw.BranchProp.Select(b => new SelectParams.BranchProp { BranchName = b.BranchNames }).ToList()
                : new List<SelectParams.BranchProp>();

            // Default: use whatever frontend passed (transaction_type if available, else system_type)
            selectParams.transactionType = createDraw.transaction_type != null && createDraw.transaction_type.Any()
                ? string.Join(",", createDraw.transaction_type)
             
                    : selectParams.transactionType; // keep existing if nothing




            var startdate = createDraw.trasactionPeriod.startCoverageDate;
            var enddate = createDraw.trasactionPeriod.endCoverageDate;


            //int totalCounts = listOfDates.Count;

            int Counter = (int)Convert.ToInt64(threshold);
            selectParams.count = Counter;
            selectParams.transactionDate = startdate.ToString("yyyy-MM-dd");
            selectParams.transactionEndDate = enddate.ToString("yyyy-MM-dd");

            selectParams.AreaName = selectParams.areaProp.Select(x => x.AreaName).ToList();
            selectParams.RegionName = selectParams.regionProp.Select(x => x.RegionName).ToList();
            selectParams.ZoneCode = selectParams.zoneProp.Select(x => x.ZoneCode).ToList();
            selectParams.BranchName = selectParams.branchProp.Select(x => x.BranchName).ToList();

            var tasks = new List<Task<Response>>();

            var errorMessages = new List<string>();

            foreach (int serviceId in createDraw.service_id)
            {
                foreach (string systemType in createDraw.system_type)
                {
                    int currentServiceId = serviceId;
                    string currentSystemType = systemType;

                    var currentArea = selectParams.AreaName?.ToList();
                    var currentRegion = selectParams.RegionName?.ToList();
                    var currentZone = selectParams.ZoneCode?.ToList();
                    var currentBranch = selectParams.BranchName?.ToList();

                    tasks.Add(Task.Run(() =>
                    {
                        try
                        {
                     


                            var clonedParams = new SelectParams
                            {
                                
                                AreaName = currentArea,
                                RegionName = currentRegion,
                                ZoneCode = currentZone,
                                BranchName = currentBranch,

                                count = selectParams.count,
                                transactionDate = selectParams.transactionDate,
                                transactionEndDate = selectParams.transactionEndDate,
                                transactionType = selectParams.transactionType,
                                serviceId = currentServiceId,
                                 isNational = selectParams.isNational,
                                 promoType = selectParams.promoType,
                                serviceName = selectParams.serviceName
                            };
                            _logger.Info($"Params {clonedParams.serviceId} ");

                            var types = createDraw.type_id;
                            _logger.Info($"Executing Service ID: {currentServiceId}, System Type: {currentSystemType}");
                            Response singleResponse = currentServiceId switch
                            {
                                
                                >= 1 and <= 75 => null, 

                            
                                _ => null
                            };

                            if (singleResponse != null)
                            {
                                singleResponse.service_id = currentServiceId;
                                singleResponse.system_type = currentSystemType;
                                return singleResponse;
                            }

                            return null;
                        }
                        catch (Exception ex)
                        {
                            return new Response
                            {
                                code = 500,
                                message = $"Exception for service_id {currentServiceId} systemType {currentSystemType}: {ex.Message}",
                                service_id = currentServiceId,
                                system_type = currentSystemType
                            };
                        }
                    }));
                }
            }

            // ✅ Batch handling for all Milyonaryo IDs together
            var milyonaryoIds = createDraw.service_id.Where(id => id >= 1 && id <= 77).ToList();
            if (milyonaryoIds.Any())
            {
                var batchParams = CloneSelectParams(selectParams);
                batchParams.transactionType = createDraw.transaction_type != null && createDraw.transaction_type.Any()
                    ? string.Join(",", createDraw.transaction_type)
                    : createDraw.system_type != null && createDraw.system_type.Any()
                        ? string.Join(",", createDraw.system_type)
                        : batchParams.transactionType; // keep existing

                // ✅ Check if ELOAD and ID 11 — handle specially
                if ((milyonaryoIds.Contains(11) && batchParams.transactionType.Equals("ELOAD", StringComparison.OrdinalIgnoreCase)) ||
                    (milyonaryoIds.Contains(4) && batchParams.transactionType.Equals("DEFAULT", StringComparison.OrdinalIgnoreCase)))
                {
                    tasks.Add(Task.Run(() =>
                    {
                        try
                        {
                            // You might want to log which specific ID triggered the call
                            _logger.Info($"Executing WalletEloadController for transaction: {batchParams.transactionType}");
                            return new WalletEloadController().WalletEload(batchParams);
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Exception in WalletEloadController: {ex.Message}", ex);
                            return new Response
                            {
                                code = 500,
                                message = $"Exception in WalletEloadController: {ex.Message}",
                                // Using the actual ID from params if available, or a fallback
                                service_id = milyonaryoIds.Contains(11) ? 11 : 4,
                                system_type = batchParams.transactionType
                            };
                        }
                    }));
                }
                else
                {
                    // Default behavior — go to RaffleController
                    tasks.Add(Task.Run(() =>
                    {
                        try
                        {
                            _logger.Info($"Executing batched Milyonaryo for IDs: {string.Join(",", milyonaryoIds)}");
                            return new RaffleController().Raffle(batchParams, milyonaryoIds);
                        }
                        catch (Exception ex)
                        {
                            _logger.Error($"Exception in Milyonaryo batch call: {ex.Message}", ex);
                            return new Response
                            {
                                code = 500,
                                message = $"Exception in Milyonaryo batch call: {ex.Message}",
                                service_id = -1,
                                system_type = "MILYONARYO"
                            };
                        }
                    }));
                }
            }





            var allResults = await Task.WhenAll(tasks);
            var progressUpdates = new List<ServiceProgress>();
            // Handle results
            foreach (var result in allResults)
            {
                if (result == null)
                {
                    progressUpdates.Add(new ServiceProgress
                    {
                        serviceId = -1,
                        systemType = "Unknown",
                        status = "Failed",
                        message = "Task returned null"
                    });
                    continue;
                }

                if (result.code == 200 && result.data is IEnumerable<SelectedTransaction> data)
                {
                    listOfTransactions.AddRange(data);
                }

                progressUpdates.Add(new ServiceProgress
                {
                    serviceId = result.service_id,
                    systemType = result.system_type,
                    status = result.code == 200 ? "Success" : "Failed",
                    message = result.message ?? "No message"
                });
            }

            if (listOfTransactions.Count == 0)
            {
                _logger.Error(
                             createDraw.service_name != null && createDraw.service_name.Any()
                                 ? $"No transactions found from any service {string.Join(", ", createDraw.service_name)}. Aborting draw creation."
                                 : "No transactions found from any service. Aborting draw creation."
                         );

                return StatusCode(404, new Response
                {
                    code = 404,
                    message = $"No Transaction Found",
                    data = null
                });
            }

            // Optionally log or throw
            if (errorMessages.Any())
            {
                // Log to file, DB, or show in UI
                _logger.Error("One or more service calls failed:\n" + string.Join("\n", errorMessages));

                // Optionally throw
                throw new Exception("Some service calls failed: \n" + string.Join("\n", errorMessages));
            }





            //Insertion to Draws table and Entries table
            using (var con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using var transaction = con.BeginTransaction(IsolationLevel.ReadCommitted);

                try
                {
                    // SHARED PRE-COMPUTED VALUES

                    bool isEloadPromo = string.Equals(
                          createDraw.promo_type,
                          "ELOAD PROMO",
                          StringComparison.OrdinalIgnoreCase
                      );

                    bool isEloadRetailerPromo = string.Equals(
                        createDraw.promo_type,
                        "ELOAD RETAILER PROMO",
                        StringComparison.OrdinalIgnoreCase
                    );

                    string isNational = createDraw.isNationalDraw ? "ENABLED" : "DISABLED";

                    string ZoneName = createDraw.hasSelectedZone && createDraw.ZoneProp != null
                        ? string.Join(",", createDraw.ZoneProp.Select(z => z.ZoneName))
                        : string.Empty;

                    string RegionName = createDraw.hasSelectedRegion && createDraw.RegionProp != null
                        ? string.Join(",", createDraw.RegionProp.Select(r => r.RegionName))
                        : string.Empty;

                    string AreaName = createDraw.hasSelectAreacode && createDraw.AreaProp != null
                        ? string.Join(",", createDraw.AreaProp.Select(a => a.AreaName))
                        : string.Empty;

                    string BranchNames = createDraw.hasSelectedBranch && createDraw.BranchProp != null
                        ? string.Join(",", createDraw.BranchProp.Select(b => b.BranchNames))
                        : string.Empty;

                    ulong totalEntries = Convert.ToUInt64(threshold);

                    // Start is exactly 00:00:00 of that day
                    DateTime beginDate = createDraw.trasactionPeriod.startCoverageDate.Date;

                    // End moves to 23:59:59.999 of that day to catch late-night transactions
                 //   DateTime endDate = createDraw.trasactionPeriod.endCoverageDate.Date.AddDays(1).AddTicks(-1);
                    // This results in 2026-03-30 23:59:59
                    DateTime endDate = createDraw.trasactionPeriod.endCoverageDate.Date.AddDays(1).AddSeconds(-1);

                    // Promo Date usually just needs the date part
                    DateTime promoDate = createDraw.promoPeriod.Date;

                    string jsonData = JsonConvert.SerializeObject(listOfTransactions);


                    if (isEloadPromo || isEloadRetailerPromo)
                    {
                        // ELOAD PROMO → MANUAL DRAW + MANUAL ENTRIES

                        var parameters = new DynamicParameters();

                        parameters.Add("drawID", dbType: DbType.Int32, direction: ParameterDirection.Output);
                        parameters.Add("userID", createDraw.user_id);
                        parameters.Add("controlNumber", createDraw.controlNumber);
                        parameters.Add("drawName", createDraw.drawName);
                        parameters.Add("beginningDate", beginDate, DbType.DateTime);
                        parameters.Add("endingDate", endDate, DbType.DateTime);
                        parameters.Add("drawValidDate", promoDate, DbType.Date);
                        parameters.Add("drawExpiration", promoDate, DbType.Date);
                        parameters.Add("serviceName", string.Join(",", createDraw.service_name));
                        parameters.Add("transactionType", string.Join(",", createDraw.transaction_type));
                        parameters.Add("systemType", string.Join(",", createDraw.system_type));
                        parameters.Add("isNational", isNational);
                        parameters.Add("promoStatus", "ACTIVE");
                        parameters.Add("promoType", createDraw.promo_type);
                        parameters.Add("zoneName", ZoneName);
                        parameters.Add("regionName", RegionName);
                        parameters.Add("areaName", AreaName);
                        parameters.Add("branchNames", BranchNames);
                        parameters.Add("totalEntries", listOfTransactions.Count);
                        parameters.Add("NoOfDraws", listOfTransactions.Count);

                        int result = con.Execute(
                            Queries.Instance.insert_draws,
                            parameters,
                            transaction,
                            commandType: CommandType.StoredProcedure
                        );

                        if (result != 1)
                            throw new Exception("Insert draw failed");

                        int drawID = parameters.Get<int>("drawID");

                        foreach (var txn in listOfTransactions)
                        {
                            txn.draw_id = drawID;
                            txn.control_number = createDraw.controlNumber;
                        }
                         jsonData = JsonConvert.SerializeObject(listOfTransactions);

                        var insertParams = new DynamicParameters();
                        insertParams.Add("@entries_json", jsonData);

                        int entriesResult = con.Execute(
                            Queries.Instance.insert_entries,
                            insertParams,
                            transaction,
                            commandType: CommandType.StoredProcedure,
                            commandTimeout: 180
                        );

                        if (entriesResult == 0)
                            throw new Exception("Insert entries failed");

                        transaction.Commit();

                        return StatusCode(200, new Response
                        {
                            code = 200,
                            message = "Success",
                            data = drawID
                        });
                    }
                    else
                    {
                        // NON-ELOAD PROMO → AUTO ENTRY STORED PROCEDURE

                        var p = new DynamicParameters();

                        p.Add("o_drawID", dbType: DbType.Int32, direction: ParameterDirection.Output);
                        p.Add("p_userID", createDraw.user_id);
                        p.Add("p_controlNumber", createDraw.controlNumber);
                        p.Add("p_drawName", createDraw.drawName);
                        p.Add("p_beginningDate", beginDate, DbType.DateTime);
                        p.Add("p_endingDate", endDate, DbType.DateTime);
                        p.Add("p_drawValidDate", promoDate, DbType.Date);
                        p.Add("p_drawExpiration", promoDate, DbType.Date);
                        p.Add("p_serviceName", string.Join(",", createDraw.service_name));
                        p.Add("p_transactionType", string.Join(",", createDraw.transaction_type));
                        p.Add("p_systemType", string.Join(",", createDraw.system_type));
                        p.Add("p_isNational", isNational);
                        p.Add("p_promoStatus", "ACTIVE");
                        p.Add("p_promoType", createDraw.promo_type);
                        //p.Add("p_zoneId", ZoneName);
                        //p.Add("p_regionName", RegionName);
                        //p.Add("p_areaName", AreaName);
                        //p.Add("p_branchNames", BranchNames);

                        p.Add("p_zoneId",
                        (selectParams.isNational == 1) ? null :
                        (selectParams.ZoneCode?.Any() == true ? string.Join(",", selectParams.ZoneCode) : null));

                        // 2. Region names
                        p.Add("p_regionName", (selectParams.isNational == 1) ? null :
                            (selectParams.RegionName?.Any() == true ? string.Join(",", selectParams.RegionName) : null));

                        // 3. Area names
                        p.Add("p_areaName", (selectParams.isNational == 1) ? null :
                            (selectParams.AreaName?.Any() == true ? string.Join(",", selectParams.AreaName) : null));

                        // 4. Branch names
                        p.Add("p_branchNames", (selectParams.isNational == 1) ? null :
                            (selectParams.BranchName?.Any() == true ? string.Join(",", selectParams.BranchName) : null));

                        con.Execute(
                            "sp_create_draw_auto_entries",
                            p,
                            transaction,
                            commandType: CommandType.StoredProcedure,
                            commandTimeout: 300
                        );

                        int drawID = p.Get<int>("o_drawID");

                        transaction.Commit();

                        return StatusCode(200, new Response
                        {
                            code = 200,
                            message = "Success",
                            data = drawID
                        });
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    _logger.Fatal($"RAFFLE ERROR: {ex.Message}");
                    return StatusCode(500, new Response
                    {
                        code = 500,
                        message = ex.Message,
                        data = ex.ToString()
                    });
                }
            }

        }


        private SelectParams CloneSelectParams(SelectParams original)
        {
            return new SelectParams
            {
                ZoneCode = original.ZoneCode,
                AreaName = original.AreaName,
                RegionName = original.RegionName,
                BranchName = original.BranchName?.ToList(),
                transactionDate = original.transactionDate,
                transactionEndDate = original.transactionEndDate,
                transactionType = original.transactionType,
                count = original.count,
                isNational = original.isNational,
               serviceId = original.serviceId,
                promoType = original.promoType,
                serviceName = original.serviceName
            };
        }

    }

}