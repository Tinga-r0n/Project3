using Microsoft.AspNetCore.Mvc;
using RaffleWebApi.Models;
using MySql.Data.MySqlClient;
using Dapper;
using System.Data;
using RaffleWebApi.Helpers;
using log4net.Config;
using log4net;

namespace RaffleWebApi.Controllers.Transtype
{
    [ApiController]
    public class TranstypeController : ControllerBase
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(TranstypeController));

        [HttpGet ("api/v1/transtype/")]
        public IActionResult Index()
        {
            XmlConfigurator.Configure(new FileInfo("log4net.config"));
            using (MySqlConnection con = new MySqlConnection(Connection.Instance.RaffleConnection)) 
            {
                con.Open();
                try
                {
                    var result = con.Query<object>(Queries.Instance.get_services_and_transTypes, null, null, false, 60,CommandType.Text);
                    if(result == null) 
                    {
                        _logger.Error("Not Found Transtype");
                        return StatusCode(404, new Response { code = 404, message = "Not Found", data = null });
                    }
                    _logger.Info("Success Transtype");
                    return StatusCode(200, new Response { code = 200, message = "Success", data = result });
                }
                catch (Exception ex)
                {
                    _logger.Fatal($"Error Found {ex.Message}|{ex.InnerException}");
                    return StatusCode(500, new Response { code = 500, message = ex.Message, data = ex.ToString() });
                }
            }  
        }
    }
}
