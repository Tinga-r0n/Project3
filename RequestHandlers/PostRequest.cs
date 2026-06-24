using RaffleWebApi.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;
using System.Net.Mime;
using RaffleWebApi.Helpers;

namespace MLRentalWebApp.RequestHandlers
{
    public class PostRequest
    {
        private readonly IConfiguration _configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
        HttpContent content;
        public async Task<Response> PostRequestHandler(Object data,Uri uri,string? token, string? CustomHeader, string? CustomValue)
        {
            string secretHashKey = _configuration.GetSection("Credentials")["secret_hash_key"];
            var apiResp = new HttpResponseMessage();
            string json = String.Empty;
            if (data != null) 
            {
                json = JsonConvert.SerializeObject(data);
                content = new StringContent(json, Encoding.UTF8, "application/json");
            }
            using (HttpClient client = new HttpClient()) 
            {
                var request = new HttpRequestMessage();
                request.Method = HttpMethod.Post;
                request.RequestUri = uri;
                if (data!= null) 
                {
                    request.Content = content;
                }
                if (token != null)
                {
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
                apiResp = await client.SendAsync(request);
            }

            if (apiResp.StatusCode == HttpStatusCode.OK || apiResp.StatusCode == HttpStatusCode.Created)
            {    //SUCCESS
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (!string.IsNullOrEmpty(apiresult))
                {//SUCCESS WITH DATA
                    Response result = JsonConvert.DeserializeObject<Response>(apiresult);

                    return new Response { code = 200, message = "Success", data = result.data.ToString()};
                }
                else
                {//SUCCESS BUT NO DATA RECEIVED
                    return new Response { code = 100, message = $"Something Went Wrong \nErrorCode({100})", data = apiresult };
                }
            }
            else if (apiResp.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var apiresult = apiResp.Content?.ReadAsStringAsync().Result;
                if (apiresult.Contains("ACCOUNT_NOT_COMPANY_WALLET_ERROR"))
                {
                    return new Response { code = 402, message = $"ACCOUNT NOT COMPANY WALLET \nErrorCode({402})", data = apiresult.ToString() };
                }
                else if (apiresult.Contains("INSUFFICIENT_BALANCE"))
                {
                    return new Response { code = 402, message = $"INSUFFICIENT BALANCE \nErrorCode({402})", data = apiresult.ToString() };
                }
                else
                {
                    return new Response { code = 404, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({404})", data = apiresult };
                }
            }
            else if (apiResp.StatusCode == HttpStatusCode.BadRequest)
            {
                var apiresult = apiResp.Content?.ReadAsStringAsync().Result;
                if (apiresult.Contains("CASH_TRANSFER_NOT_ENOUGH_BALANCE_ERROR_CODE"))
                {
                    return new Response { code = 400, message = "CASH_TRANSFER_NOT_ENOUGH_BALANCE_ERROR_CODE", data = apiresult.ToString() };
                }
                else if (apiresult.Contains("No_Data_Found"))
                {
                    return new Response { code = 400, message = "User does not exist", data = apiresult.ToString()};
                }
                else 
                {
                    return new Response { code = 400, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({400})", data = apiresult.ToString() };
                }
            }
            else if (apiResp.StatusCode == HttpStatusCode.NotFound)
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("CUSTOMER_NOT_FOUND"))
                {
                    return new Response { code = 404, message = $"CUSTOMER NOT FOUND \nErrorCode({404})", data = apiresult };
                }
                else if (apiresult.Contains("MONEY_ACCOUNT_SPECIAL_NOT_FOUND_ERROR"))
                {
                    return new Response { code = 404, message = "MONEY_ACCOUNT_SPECIAL_NOT_FOUND_ERROR", data = apiresult };
                }
                else
                {
                    return new Response { code = 404, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({404})", data = apiresult };
                }
            }
            else if (apiResp.StatusCode == HttpStatusCode.InternalServerError)
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("TIER_UPDATE_FAILED_ERROR"))
                {
                    return new Response { code = 500, message = "TIER_UPDATE_FAILED_ERROR", data = apiresult };
                }
                return new Response { code = 500, message = $"Something Went Wrong \nErrorCode({500})", data = apiresult };
            }
            else if (apiResp.StatusCode == HttpStatusCode.Unauthorized)
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("INVALID_JWT_TOKEN"))
                {
                    return new Response { code = 401, message = $"INVALID_JWT_TOKEN \nErrorCode({401})", data = apiresult };
                }
                else if (apiresult.Contains("Security Policy Violation"))
                {
                    return new Response { code = 401, message = $"Block By OCI Policy", data = apiresult };
                }
                else
                {
                    return new Response { code = 401, message = $"Something Went Wrong \nErrorCode({500})", data = apiresult };
                }
            }
            else
            {    //OTHER ERROR
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (!string.IsNullOrEmpty(apiresult))
                {
                    return new Response { code = 100, message = apiresult.ToString(), data = apiresult };
                }

                else
                {
                    return new Response { code = 100, message = $"Something Went Wrong \nErrorCode({100})" };
                }
            }
        }
    }
}
