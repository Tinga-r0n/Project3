using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using Dapper;
using System.Text;

namespace RaffleWebApi.Controllers.UserAuth
{
    [ApiController]
    public class RegisterController : ControllerBase
    {
        [HttpPost ("api/v1/Register")]
        public IActionResult Index([FromBody] UserReg user)
        {
            string adminuser = Connection.Instance.admin_user;
            string adminpass = Connection.Instance.admin_pass;
            string current_date = DateTime.Now.ToString("yyyy-MM-dd");
            string HashRef = $"{adminuser}|{adminpass}|{current_date}";

            var String4Hash = Encoding.UTF8.GetBytes(HashRef);
            var HashedString = new Hash().getHashString(String4Hash);

            if (!user.hash_key.Equals(HashedString)) 
            {
                return StatusCode(401, new Response { code = 401, message = "Unauthorized Access" });
            }

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                using MySqlTransaction transaction = con.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
                try
                {
                    var result = con.Execute(Queries.Instance.insert_user, new { firstName = user.first_name.ToUpper(), lastName = user.last_name.ToUpper(), middleName = user.middle_name.ToUpper(), userSuffix = (user.suffix == null || user.suffix == "") ? "N/A" : user.suffix.ToUpper(), userEmail = user.email_address, userStatus = "ACTIVE" }, transaction, 60, CommandType.StoredProcedure);
                    if (result != 1)
                    {
                        transaction.Rollback();
                        return StatusCode(404, new Response { code = 404, message = "No Data Found", data = null });
                    }
                    transaction.Commit();
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result.ToString() });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }
        [HttpPost("api/v1/Validate")]
        public IActionResult Validate([FromBody] ValidateParams payload)
        {
            string adminuser = Connection.Instance.admin_user;
            string adminpass = Connection.Instance.admin_pass;
            string current_date = DateTime.Now.ToString("yyyy-MM-dd");
            string HashRef = $"{payload.email}|{adminuser}|{adminpass}|{current_date}";

            var String4Hash = Encoding.UTF8.GetBytes(HashRef);
            var HashedString = new Hash().getHashString(String4Hash);

            if (!payload.hashed_payload.Equals(HashedString))
            {
                return StatusCode(401, new Response { code = 401, message = "Access Denied" });
            }

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                try
                {
                    var result = con.Query<dynamic>(Queries.Instance.get_user_details, new { email = payload.email }, null, false, 60, CommandType.StoredProcedure).ToList();
                    if (result.Count == 0)
                    {
                        return StatusCode(404, new Response { code = 404, message = "No Data Found", data = null });
                    }
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result[0].user_id.ToString() });
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }
        }
    }
}
