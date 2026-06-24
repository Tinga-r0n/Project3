using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using RaffleWebApi.Models;

namespace MLRentalWebApp.RequestHandlers
{
    public class GetRequest
    {

        public Response GetRequestHandler(Uri uri,string? token)
        {
            HttpClient client = new HttpClient();
            var request = new HttpRequestMessage();
            request.Method = HttpMethod.Get;
            request.RequestUri = uri;
            if (token != null) 
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            var apiResp = client.SendAsync(request).GetAwaiter().GetResult();

            if (apiResp.StatusCode == HttpStatusCode.OK || apiResp.StatusCode == HttpStatusCode.Created)
            {    //SUCCESS
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (!string.IsNullOrEmpty(apiresult))
                {//SUCCESS WITH DATA
                    return new Response { code = 200, message = "Success", data = apiresult};
                }
                else
                {//SUCCESS BUT NO DATA RECEIVED
                    return new Response { code = 100, message = $"Something Went Wrong \nErrorCode({100})", data = apiresult };
                }
            }
            else if(apiResp.StatusCode == HttpStatusCode.UnprocessableEntity) 
            {
                var apiresult = apiResp.Content?.ReadAsStringAsync().Result;
                if (apiresult.Contains("ACCOUNT_NOT_COMPANY_WALLET_ERROR")) 
                {
                    return new Response { code = 402, message = $"ACCOUNT NOT COMPANY WALLET ERROR \nErrorCode({500})", data = apiresult.ToString() };
                }
                else if(apiresult.Contains("INSUFFICIENT_BALANCE")) 
                {
                    return new Response { code = 422, message = $"INSUFFICIENT BALANCE \nErrorCode({422})", data = apiresult.ToString() };
                }
                else 
                {
                    return new Response { code = 402, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({402})", data = apiresult };
                }
            }
            else if (apiResp.StatusCode == HttpStatusCode.BadRequest) 
            {
                var apiresult = apiResp.Content?.ReadAsStringAsync().Result;
                if (apiresult.Contains("CASH_TRANSFER_NOT_ENOUGH_BALANCE_ERROR_CODE"))
                {
                    return new Response { code = 400, message = $"CASH TRANSFER NOT ENOUGH BALANCE \nErrorCode({400})", data = apiresult.ToString() };
                }
                return new Response { code = 400, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({400})", data = apiresult.ToString() };
            }
            else if(apiResp.StatusCode == HttpStatusCode.NotFound) 
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("CUSTOMER_NOT_FOUND"))
                {
                    return new Response { code = 404, message = $"CUSTOMER NOT FOUND \nErrorCode({404})", data = apiresult };
                }
                else if (apiresult.Contains("MONEY_ACCOUNT_SPECIAL_NOT_FOUND_ERROR")) 
                {
                    return new Response { code = 404, message = $"MONEY ACCOUNT SPECIAL NOT FOUND \nErrorCode({404})", data = apiresult };
                }
                else if (apiresult.Contains("COMPANY_ACCOUNTS_NOT_FOUND_ERROR"))
                {
                    return new Response { code = 404, message = $"COMPANY_ACCOUNTS_NOT_FOUND \nErrorCode({404})", data = apiresult };
                }
                else 
                {
                    return new Response { code = 404, message = $"UNDECLARED ERROR RESPONSE \nErrorCode({404})", data = apiresult };
                }
            }
            else if(apiResp.StatusCode == HttpStatusCode.InternalServerError) 
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("TIER_UPDATE_FAILED_ERROR"))
                {
                    return new Response { code = 500, message = $"TIER UPDATE FAILED \nErrorCode({500})", data = apiresult };
                }
                return new Response { code = 500, message = $"Something Went Wrong \nErrorCode({500})", data = apiresult };
            }
            else if(apiResp.StatusCode == HttpStatusCode.Unauthorized)
            {
                var apiresult = apiResp.Content.ReadAsStringAsync().Result;
                if (apiresult.Contains("INVALID_JWT_TOKEN"))
                {
                    return new Response { code = 401, message = $"INVALID_JWT_TOKEN \nErrorCode({401})", data = apiresult };
                }
                else if(apiresult.Contains("Security Policy Violation")) 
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
                    return new Response { code = 100, message = $"Something Went Wrong \nErrorCode({500})", data = apiresult };
                }

                else
                {
                    return new Response { code = 100, message = $"Something Went Wrong \nErrorCode({500})" };
                }

            }
        }
    }
}
