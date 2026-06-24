using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using Dapper;
using log4net;

namespace RaffleWebApi.Controllers.SelectRegion
{
    [ApiController]
    public class SelectRegionController : ControllerBase
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(SelectRegionController));

        [HttpGet("/api/v1/SelectRegion")]
        public IActionResult Index([FromQuery] string ids, [FromQuery] string system_types, [FromQuery] string zonecode)
        
        {
            if (string.IsNullOrWhiteSpace(ids) || string.IsNullOrWhiteSpace(system_types) || string.IsNullOrWhiteSpace(zonecode))
                return BadRequest(new Response { code = 400, message = "Missing required parameters.", data = null });

            var idList = ids.Split(',').Select(int.Parse).Distinct().ToList();
            var systemTypeList = system_types.Split(',').Select(x => x.Trim().ToUpper()).Distinct().ToList();
            var zonecodes = zonecode.Split(',').Select(int.Parse).Distinct().ToList();

            var resultData = new Dictionary<string, List<dynamic>>();

            foreach (var id in idList)
            {
                foreach (var system_type in systemTypeList)
                {
                    try
                    {
                        string? connectionString = GetConnection(id, system_type);
                        string? query = GetQuery(id, system_type);

                        if (connectionString == null || query == null)
                        {
                            _logger.Warn($"No mapping found for id={id} and system_type={system_type}");
                            continue;
                        }

                        using var con = new MySqlConnection(connectionString);
                        con.Open();

                        var result = con.Query<dynamic>(query, new { zonecodes }).ToList();


                        if (!resultData.ContainsKey(system_type))
                            resultData[system_type] = new List<dynamic>();

                        resultData[system_type].AddRange(result);

                        _logger.Info($"Fetched {result.Count} regions for id={id}, system_type={system_type}");
                    }
                    catch (Exception ex)
                    {
                        _logger.Fatal($"Error fetching region for id={id}, system_type={system_type} - {ex.Message}", ex);
                    }
                }
            }

            if (resultData.Count == 0)
                return NotFound(new Response { code = 404, message = "No region data found for provided inputs.", data = null });

            return Ok(new Response { code = 200, message = "Success", data = resultData });
        }

        private string? GetConnection(int id, string systemType) =>
            (id, systemType) switch
            {
                (1, "KPX") => Connection.Instance.KPXConnection,
                (1, "KP7") => Connection.Instance.DomesticConnection,
                (2, _) => Connection.Instance.GlobalConnection,
                (3, "KP7") => Connection.Instance.BillsPayConnection,
                (3, _) => Connection.Instance.KPXConnection,
                (4, "KP7") => Connection.Instance.DomesticConnection,
                (5, _) => Connection.Instance.QCLConnection,
                (6, "KPX") => Connection.Instance.KPXConnection,
                (7, "KPX") => Connection.Instance.KPXConnection,
                var t when t.systemType == "KPX" && t.id >= 16 && t.id <= 77 => Connection.Instance.KPXConnection,
                (77, "KPX") => Connection.Instance.LoansConnection,
                _ => null
            };

        private string? GetQuery(int id, string systemType) =>
            (id, systemType) switch
            {
                (1, "KPX") => Queries.Instance.get_region_from_kpx,
                (1, "KP7") => Queries.Instance.get_region_from_domestic_kp7,
                (2, _) => Queries.Instance.get_region_from_international,
                (3, "KP7") => Queries.Instance.get_region_from_billspayment,
                (3, _) => Queries.Instance.get_region_from_kpx,
                (4, "KP7") => Queries.Instance.get_region_from_domestic_kp7,
                (5, _) => Queries.Instance.get_region_from_qcl_kpx,
                (6, "KPX") => Queries.Instance.get_region_from_kpx,
                (7, "KPX") => Queries.Instance.get_region_from_kpx,
                var t when t.systemType == "KPX" && t.id >= 16 && t.id <= 77 => Queries.Instance.get_region_from_kpx,
                (77, "KPX") => Queries.Instance.get_region_from_loans,
                _ => null
            };
    }
}
