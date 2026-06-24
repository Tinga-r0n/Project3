using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using MySqlX.XDevAPI.Common;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Security.Claims;

namespace RaffleWebApi.Controllers.Module
{
    public class DrawState
    {
        public int remaining_draws { get; set; }
        public int remaining_entries { get; set; }
    }
    [ApiController]
    public class SelectWinnersController : SecureModuleControllerBase
    {
        [HttpGet ("api/v1/SelectEntry/{entry_id}/{prize_id}/{draw_id}")]
        public IActionResult Index(int entry_id,int prize_id,int draw_id)
        {
            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var res = con.QuerySingleOrDefault<DrawState>(
                      Queries.Instance.update_draw_state,
                        new { prizeID = prize_id, drawID = draw_id, isSelected = 1 },
                        transaction,
                        commandType: CommandType.StoredProcedure
                    );

                    if (res == null)
                    {
                        return StatusCode(500, new Response { code = 500, message = "Failed to update draw state.", data = null });
                    }

                    // Business rule check: must have both > 0
                    if (res.remaining_draws == -1 || res.remaining_entries == -1)
                    {
                        return StatusCode(400, new Response
                        {
                            code = 400,
                            message = "No more draws allowed or no entries left.",
                            data = null
                        });
                    }

                    //var checkNoOfDraw = con.Query<int>(Queries.Instance.select_no_draw, new { prizeID = prize_id }, transaction,false,60, CommandType.StoredProcedure).Single();
                    //if(checkNoOfDraw <= 0) 
                    //{
                    //    transaction.Rollback();
                    //    return StatusCode(404, new Response { code = 404, message = "Out of Draw", data = null });
                    //}

                    var result = con.Query<dynamic>(Queries.Instance.get_entry, new { entryId = entry_id, drawId = draw_id }, transaction, false, 60, CommandType.StoredProcedure).ToList();
                    if (result == null || result.Count.Equals(0))
                    {
                        transaction.Rollback();
                        return StatusCode(404, new Response { code = 404, message = "Unable to get entry. Please Draw Again", data = null });
                    }
                    var update_entry = con.Execute(Queries.Instance.update_entry, new { entryId = entry_id, isPick = "Yes" }, transaction, 60, CommandType.StoredProcedure);
                    if(update_entry == 0) 
                    {
                        transaction.Rollback();
                        return StatusCode(400, new Response { code = 400, message = "UnSuccessful Update", data = null });
                    }
                    //var update_prize = con.Execute(Queries.Instance.update_prize, new { isSelected = 1, prizeID = prize_id },transaction,60, CommandType.StoredProcedure);
                    //if(update_prize == 0) 
                    //{
                    //    transaction.Rollback();
                    //    return StatusCode(400, new Response { code = 400, message = "UnSuccessful Update", data = null });
                    //}
                    //var update_no_of_draws = con.Execute(Queries.Instance.update_no_of_draws, new { isSelected = 1, drawID = draw_id }, transaction, 60, CommandType.StoredProcedure);
                    //if (update_no_of_draws == 0)
                    //{
                    //    transaction.Rollback();
                    //    return StatusCode(400, new Response { code = 400, message = "UnSuccessful Update", data = null });
                    //}

                    transaction.Commit();
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result.ToArray() });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }

        [HttpGet("api/v1/CheckAvailableDraw/{prize_id}")]
        public IActionResult CheckAvailableDraw(int prize_id)
        {

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var res = con.QuerySingleOrDefault<DrawState>(
                     Queries.Instance.get_draw_counts0,
                       new { prizeId = prize_id },
                       transaction,
                       commandType: CommandType.StoredProcedure
                   );

                    if (res == null || res.remaining_draws <= 0)
                        return Ok( new { code = 400, message = "No available draws left." });

                    return Ok(new { code = 200, message = "Draw available.", data = res });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }

        }




[HttpPost("api/v1/DeleteEntry/{entry_id}/{prize_id}")]
    public IActionResult DeleteEntry(int entry_id, int prize_id)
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
                var update_entry = con.Execute(
                    Queries.Instance.update_entry,
                    new { entryId = entry_id, isPick = "Disqualified" },
                    transaction,
                    60,
                    CommandType.StoredProcedure
                );

                if (update_entry == 0)
                {
                    transaction.Rollback();
                    return StatusCode(400, new Response
                    {
                        code = 400,
                        message = "Unsuccessful Update",
                        data = null
                    });
                }

                var update_no_of_draws = con.Execute(
                    Queries.Instance.update_prize_no_of_draws,
                    new { isSelected = 0, prizeID = prize_id },
                    transaction,
                    60,
                    CommandType.StoredProcedure
                );

                if (update_no_of_draws == 0)
                {
                    transaction.Rollback();
                    return StatusCode(400, new Response
                    {
                        code = 400,
                        message = "UnSuccessful Update",
                        data = null
                    });
                }

                transaction.Commit();
                return StatusCode(200, new Response
                {
                    code = 200,
                    message = "Successfully deleted entry!",
                    data = update_entry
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



   [HttpPost("api/v1/SubmitWinners/")]
   public IActionResult SubmitEntries([FromBody] List<SubmitWinners> winners)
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

       if (winners == null || winners.Count == 0)
       {
           return BadRequest(new Response
           {
               code = 400,
               message = "No winners submitted",
               data = null
           });
       }

       using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
       {
           con.Open();
           using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
           try
           {
               var update_entry = con.Execute(
                   Queries.Instance.insert_winners,
                   winners,
                   transaction,
                   60,
                   CommandType.StoredProcedure
               );

               if (update_entry == 0)
               {
                   transaction.Rollback();
                   return StatusCode(200, new Response
                   {
                       code = 400,
                       message = "Unsuccessful Update",
                       data = null
                   });
               }

               transaction.Commit();
               return StatusCode(200, new Response
               {
                   code = 200,
                   message = "Success",
                   data = update_entry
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
