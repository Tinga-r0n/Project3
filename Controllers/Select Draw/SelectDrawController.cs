using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using Dapper;

namespace RaffleWebApi.Controllers.SelectDraw
{
    [ApiController]
    public class SelectDrawController : ControllerBase
    {
        [HttpGet ("api/v1/SelectDraws/{id}")]
        public IActionResult Index(int id)
        {
            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                try
                {
                    var result = con.Query<dynamic>(Queries.Instance.get_draws_by_user,new { userID  = id }, null, false, 60, CommandType.StoredProcedure).ToList();
                    if (result == null || result.Count.Equals(0))
                    {
                        return StatusCode(404, new Response { code = 404, message = "No Data Found", data = null });
                    }
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result.ToArray() });
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }
    }
}
