using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using RaffleWebApi.Controllers.Module;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Security.Claims;

namespace RaffleWebApi.Controllers.Generate_Control_Number
{
    [ApiController]
    public class ControlNumberController : SecureModuleControllerBase
    {
        [HttpGet ("api/v1/GenerateControlNumber/")]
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

            string Month = DateTime.Now.ToString("MM");
            string Day = DateTime.Now.ToString("dd");
            string Year = DateTime.Now.ToString("yyyy");
            string ControlNo = $"RS-HO-{Month}{Day}{Year}-0000";

            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                con.Open();
                try
                {
                    var result = con.Query<dynamic>(
                        Queries.Instance.generate_control_number,
                        null,
                        null,
                        false,
                        60,
                        CommandType.Text
                    ).ToList();

                    if (result.Equals(null) || result.Count.Equals(0))
                    {
                        return StatusCode(200, new Response
                        {
                            code = 200,
                            message = "Success generating control no.",
                            data = ControlNo
                        });
                    }
                    else
                    {
                        var ControlNodata = new List<GenerateControlNo>();

                        foreach (var item in result)
                        {
                            string new_control_number = Convert.ToString(item.new_control_no);
                            new_control_number = AddZeros(new_control_number);
                            ControlNodata.Add(new GenerateControlNo
                            {
                                control_number = Convert.ToString(item.control_number),
                                new_control_no = $"RS-HO-{Month}{Day}{Year}-{new_control_number}"
                            });
                        }

                        string monthdayyear_ref = ControlNodata[0].control_number.Substring(6, 8);
                        if (Month == monthdayyear_ref.Substring(0, 2) && Year == monthdayyear_ref.Substring(4, 4))
                        {
                            return StatusCode(200, new Response
                            {
                                code = 200,
                                message = "Success generating control no.",
                                data = ControlNodata[0].new_control_no.ToString()
                            });
                        }
                    }

                    return StatusCode(200, new Response
                    {
                        code = 200,
                        message = "Success generating control no.",
                        data = ControlNo
                    });
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new Response
                    {
                        code = 500,
                        message = $"Something Went Wrong: Error Details: [{ex.Message}]",
                        data = ex.ToString()
                    });
                }
            }
        }
        public static string AddZeros(string inputString)
        {
            if (inputString.Length != 4)
            {
                inputString = inputString.PadLeft(4, '0');
            }
            return inputString;
        }
    }
}
