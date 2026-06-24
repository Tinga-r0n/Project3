using Azure;
using log4net;
using log4net.Config;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Text;
using Response = RaffleWebApi.Models.Response;
namespace RaffleWebApi.Controllers.Module
{
    public class CheckConnectionModule : Controller
    {
        private static readonly ILog _logger = LogManager.GetLogger(typeof(CreateDrawModule));
        StringBuilder response = new StringBuilder();

        [HttpGet("api/v1/CheckConnection")]
        public Response Index()
        {
            XmlConfigurator.Configure(new FileInfo("log4net.config"));

            //KPX
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.KPXConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to KPX DB] ");
            }
            catch(Exception ex)
            {
                response.Append(" [Unable to Connect to KPX DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //INTERNATIONAL
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.GlobalConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to Global DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to Global DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //DOMESTIC
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.DomesticConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to Domestic DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to Domestic DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //ELOAD
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.EloadConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to Eload DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to Eload DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //WESTERN UNION 
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.KPXConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to WESTERN UNION DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to WESTERN UNION DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //QCL
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.QCLConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to QCL DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to QCL DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            //BILLSPAYMENT
            try
            {
                using (MySqlConnection con = new MySqlConnection(Connection.Instance.BillsPayConnection))
                {
                    con.Open();
                }
                response.Append(" [Success in Connecting to BILLSPAYMENT DB] ");
            }
            catch (Exception ex)
            {
                response.Append(" [Unable to Connect to BILLSPAYMENT DB] : " + ex.ToString());
                _logger.Info(response.ToString());
            }

            return new Response { code = 200, message = "Check Connection", data = JsonConvert.SerializeObject(response) };
        }
    }
}
