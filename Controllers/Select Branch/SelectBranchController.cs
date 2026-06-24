using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using Dapper;
namespace RaffleWebApi.Controllers.Select_Branch
{
    public class SelectBranchController : Controller
    {

        [HttpGet("api/v1/SelectBranch")]


        public IActionResult Index(
            [FromQuery] string ids,
            [FromQuery] string system_types,
            [FromQuery] string zonecode,
            [FromQuery] string regioncode,
            [FromQuery] string areacode)
        {
            if (string.IsNullOrWhiteSpace(ids) || string.IsNullOrWhiteSpace(system_types) || string.IsNullOrWhiteSpace(regioncode))
                return BadRequest(new Response { code = 400, message = "Missing required parameters.", data = null });

            var idList = ids.Split(',').Select(int.Parse).Distinct().ToList();
            var systemTypeList = system_types.Split(',').Select(x => x.Trim().ToUpper()).Distinct().ToList();
            var zonecodes = zonecode.Split(',').Select(int.Parse).Distinct().ToList();
            var regioncodes = regioncode.Split(',').Select(int.Parse).Distinct().ToList();
            var areacodes = areacode
             .Split(',')
             .Select(code => code.Trim())
             .Where(code => !string.IsNullOrEmpty(code))
             .Distinct()
             .ToList();



            var resultData = new Dictionary<string, List<dynamic>>();

            foreach (var id in idList)
            {
                foreach (var systemType in systemTypeList)
                {
                    try
                    {
                        string? connectionString = GetConnection(id, systemType);
                        string? query = GetQuery(id, systemType);

                        if (connectionString == null || query == null)
                            continue;

                        using var con = new MySqlConnection(connectionString);
                        con.Open();

                        var result = con.Query<dynamic>(query, new { zonecodes, regioncodes, areacodes }).ToList();

                        if (!resultData.ContainsKey(systemType))
                            resultData[systemType] = new List<dynamic>();

                        resultData[systemType].AddRange(result);
                    }
                    catch (Exception ex)
                    {
                        // Optional logging here
                        Console.WriteLine($"Error for id={id}, system_type={systemType}: {ex.Message}");
                    }
                }
            }

            if (resultData.Count == 0)
                return NotFound(new Response { code = 404, message = "No area data found for provided inputs.", data = null });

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
                (1, "KPX") => Queries.Instance.get_branch_from_kpx,
                (1, "KP7") => Queries.Instance.get_branch_from_domestic_kp7,
                (2, _) => Queries.Instance.get_branch_from_international,
                (3, "KP7") => Queries.Instance.get_branch_from_billspayment,
                (3, _) => Queries.Instance.get_branch_from_kpx,
                (4, "KP7") => Queries.Instance.get_branch_from_domestic_kp7,
                (5, _) => Queries.Instance.get_branch_from_qcl_kpx,
                (6, "KPX") => Queries.Instance.get_branch_from_kpx,
                (7, "KPX") => Queries.Instance.get_branch_from_kpx,
                var t when t.systemType == "KPX" && t.id >= 16 && t.id <= 77 => Queries.Instance.get_branch_from_kpx,
                (77, "KPX") => Queries.Instance.get_branch_from_loans,
                _ => null
            };
    }

}
