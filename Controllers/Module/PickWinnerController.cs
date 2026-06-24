using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Security.Claims;
using System.Transactions;

namespace RaffleWebApi.Controllers.Module
{

    public class DrawLimitCheck
    {
        public int result { get; set; }
        public int remaining_entries { get; set; }
        public int remaining_draws { get; set; }
    }

    [ApiController]
    public class PickWinnerController : SecureModuleControllerBase
    {
        [HttpPost ("api/v1/PickSettings/")]
        public IActionResult Index([FromBody] PickParams pickParams)
        {
            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    //Check if number of unselected entries
                    //var result = con.Query<int>(Queries.Instance.check_limit_of_draws, new { noOfDraws = pickParams.no_of_draws ,drawID = pickParams.draw_id }, transaction, false, 60, CommandType.StoredProcedure).Single();
                    //if (result == 0)
                    //{
                    //    var remaining_entries = con.Query<int>(Queries.Instance.get_remaining_entries, new { drawID = pickParams.draw_id }, transaction, false, 60, CommandType.StoredProcedure).Single();
                    //    return StatusCode(422, new Response { code = 404, message = $"You've reach your limit to select entries, Remaining Entries: {remaining_entries}", data = remaining_entries });
                    //}
                    int prizeId = pickParams.prize_id;

                    // Step 1: Insert prize if not provided
                    if (prizeId == 0)
                    {
                        var parameters = new DynamicParameters();
                        parameters.Add("prizeID", dbType: DbType.Int32, direction: ParameterDirection.Output);
                        parameters.Add("drawID", pickParams.draw_id, DbType.Int32);
                        parameters.Add("noOfDraws", pickParams.no_of_draws, DbType.Int64);
                        parameters.Add("userID", pickParams.user_id, DbType.Int32);
                        parameters.Add("prizeName", pickParams.description, DbType.String, size: 50);

                        con.Execute(Queries.Instance.insert_pick_settings, parameters, transaction, 60, CommandType.StoredProcedure);

                        prizeId = parameters.Get<int>("prizeID"); // get generated prize_id
                        pickParams.prize_id = prizeId;
                    }

                    // Step 2: Now do the limit check with a valid prize_id
                    var check = con.QuerySingleOrDefault<DrawLimitCheck>(
                        Queries.Instance.check_limit_of_draws,
                        new { noOfDraws = pickParams.no_of_draws, drawID = pickParams.draw_id, prizeID = prizeId },
                        transaction,
                        commandType: CommandType.StoredProcedure
                    );

                    if (check == null)
                    {
                        transaction.Rollback();
                        return StatusCode(500, new Response
                        {
                            code = 500,
                            message = "Validation failed: invalid draw_id or prize_id.",
                            data = null
                        });
                    }

                    if (check.result == 0)
                    {
                        transaction.Rollback();
                        return StatusCode(422, new Response
                        {
                            code = 404,
                            message = $"You've reached your limit. Remaining Entries: {check.remaining_entries}, Number of Draws: {check.remaining_draws}",
                            data = check
                        });
                    }

                    var get_entries = con.Query<dynamic>(Queries.Instance.get_entries, new { drawID = pickParams.draw_id }, transaction, false, 60, CommandType.StoredProcedure).ToList();

                    PickEntries pickEntries = new PickEntries();
                    pickEntries.prize_id = prizeId;
                    List<Entries> entries = new List<Entries>();
                    if (get_entries.Count != 0) 
                    {
                       foreach ( var entry in get_entries) 
                       {
                            entries.Add(new Entries {
                            entry_id = (int)entry.entry_id,
                            });
                       }
                       pickEntries.Entries = entries;
                    }
                    else 
                    {
                        transaction.Rollback();
                        return StatusCode(400, new Response { code = 200, message = "Failed to create prize settings", data = pickEntries });
                    }

                    transaction.Commit();
                    return StatusCode(200, new Response { code = 200, message = "Success", data = pickEntries });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }

        [HttpGet("api/v1/SelectPick")]
        public IActionResult PickSelect()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new Response
                {
                    code = 401,
                    message = "Invalid user token",
                    data = null
                });
            }

            using var con = new MySqlConnection(Connection.Instance.RaffleConnection);

            var draws = con.Query<dynamic>(
                Queries.Instance.get_draw_id,
                new { userId = userId },
                commandType: CommandType.StoredProcedure
            ).ToList();

            if (draws.Count == 0)
            {
                return Ok(new Response { code = 404, message = "No Draws Found", data = draws });
            }

            return Ok(new Response { code = 200, message = "Success", data = draws });
        }


        [HttpGet("api/v1/GetEntriesByDraw/{draw_id}")]
        public IActionResult GetEntriesByDraw(int draw_id)
        {
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    var entries = con.Query<dynamic>(
                        Queries.Instance.get_entries, // Uses your existing procedure
                        new { drawID = draw_id },
                        commandType: CommandType.StoredProcedure
                    ).ToList();

                    return Ok(new Response
                    {
                        code = 200,
                        message = "Success",
                        data = entries
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new Response { code = 500, message = ex.Message });
            }
        }

    }
}
