using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Security.Claims;

namespace RaffleWebApi.Controllers.Module
{
    public class DrawHistoryController : SecureModuleControllerBase
    {
        [HttpGet("api/v1/DrawHistory")]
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
                using MySqlTransaction transaction = con.BeginTransaction(IsolationLevel.ReadCommitted);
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

        [HttpGet("api/v1/DrawDetails/{draw_id}")]
        public IActionResult drawDetails(int draw_id)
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
                using MySqlTransaction transaction = con.BeginTransaction(IsolationLevel.ReadCommitted);
                try
                {
                    var draw_entries = con.Query<dynamic>(
                        Queries.Instance.draw_winners,
                        new { drawID = draw_id },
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
    

        [HttpGet ("api/v1/PickSettings/{user_id}")]
        public IActionResult PickSettings(int user_id)
        {
            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var draw_history = con.Query<dynamic>(Queries.Instance.get_draw_id, new { userId = user_id }, transaction, false, 60, CommandType.StoredProcedure).ToList();
                    if (draw_history.Count.Equals(0))
                    {
                        transaction.Rollback();
                        return StatusCode(404, new Response { code = 400, message = "No data found", data = null });
                    }
                    transaction.Commit();
                    return StatusCode(200, new Response { code = 200, message = "Success", data = draw_history.ToArray() });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }
    }
}
