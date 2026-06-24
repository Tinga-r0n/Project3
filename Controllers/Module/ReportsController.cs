using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;

namespace RaffleWebApi.Controllers.Module
{
    public class ReportsController : SecureModuleControllerBase
    {
        [HttpGet("api/v1/getDraw")]
        public IActionResult Index()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Invalid user token",
                    data = null
                });
            }

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var draw_history = con.Query<dynamic>(
                        Queries.Instance.draw_hisotry,
                        new { userId = userId },
                        transaction,
                        false,
                        60,
                        CommandType.StoredProcedure
                    ).ToList();

                    if (draw_history.Count.Equals(0))
                    {
                        transaction.Rollback();
                        return StatusCode(404, new Response
                        {
                            code = 400,
                            message = "No data found",
                            data = null
                        });
                    }

                    transaction.Commit();
                    return StatusCode(200, new Response
                    {
                        code = 200,
                        message = "Success",
                        data = draw_history.ToArray()
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response
                    {
                        code = 500,
                        message = ex.Message,
                        data = ex.ToString()
                    });
                }
            }
        }

        [HttpPost("api/v1/ReportsDetails/")]
        public IActionResult GenerateReports([FromBody] ReportsParam reports)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Invalid user token",
                    data = null
                });
            }

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var draw_entries = con.Query<dynamic>(
                        Queries.Instance.draw_winners,
                        new { drawID = reports.draw_id },
                        transaction,
                        false,
                        60,
                        CommandType.StoredProcedure
                    ).ToList();

                    if (draw_entries.Count.Equals(0))
                    {
                        transaction.Rollback();
                        return StatusCode(404, new Response
                        {
                            code = 400,
                            message = "No data found",
                            data = null
                        });
                    }

                    transaction.Commit();
                    return StatusCode(200, new Response
                    {
                        code = 200,
                        message = "Success",
                        data = draw_entries.ToArray()
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response
                    {
                        code = 500,
                        message = ex.Message,
                        data = ex.ToString()
                    });
                }
            }
        }
    }
}
