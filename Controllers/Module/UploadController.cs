using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using MiniExcelLibs;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System.Data;
using System.Transactions;

namespace RaffleWebApi.Controllers.Module
{
    [Route("api/[controller]")]
    [ApiController]
    public class UploadController : SecureModuleControllerBase
    {
        [HttpPost("batch-upload")]
        public async Task<IActionResult> UploadExcel(IFormFile file)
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

            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            var fileName = file.FileName;
            var extension = Path.GetExtension(fileName).ToLower();

            if (extension != ".xlsx" && extension != ".csv")
                return BadRequest("Please upload an Excel (.xlsx) or CSV file.");

            ExcelType excelType = extension == ".csv" ? ExcelType.CSV : ExcelType.XLSX;

            try
            {
                int insertedCount = 0;
                var duplicateRefs = new List<string>();

                using (var stream = file.OpenReadStream())
                {
                    if (stream.CanSeek)
                        stream.Position = 0;

                    var rows = MiniExcel.Query(stream, useHeaderRow: true, excelType: excelType)
                                        ?.Cast<IDictionary<string, object>>()
                                        ?.ToList();

                    var validRows = rows?.Where(r => !string.IsNullOrWhiteSpace(GetValue(r, "full_name"))).ToList();

                    if (validRows == null || validRows.Count == 0)
                        return BadRequest("The file appears to be empty.");

                    using (var conn = new MySqlConnection(Connection.Instance.RaffleConnection))
                    {
                        await conn.OpenAsync();

                        using (var transaction = await conn.BeginTransactionAsync())
                        {
                            string logQuery = @"INSERT INTO uploaded_file (file_name, entry_count, created_at) 
                                       VALUES (@FileName, @EntryCount, @CreatedAt);
                                       SELECT LAST_INSERT_ID();";

                            var uploadId = await conn.ExecuteScalarAsync<int>(logQuery, new
                            {
                                FileName = fileName,
                                EntryCount = validRows.Count,
                                CreatedAt = DateTime.Now
                            }, transaction);

                            foreach (var row in validRows)
                            {
                                string refNo = GetValue(row, "reference_no");

                                using (var cmd = new MySqlCommand("sp_BatchInsertCustomers", conn))
                                {
                                    cmd.Transaction = transaction;
                                    cmd.CommandType = CommandType.StoredProcedure;
                                    cmd.Parameters.AddWithValue("p_upload_id", uploadId);
                                    cmd.Parameters.AddWithValue("p_full_name", GetValue(row, "full_name"));
                                    cmd.Parameters.AddWithValue("p_reference_no", refNo);
                                    cmd.Parameters.AddWithValue("p_transaction_type", GetValue(row, "transaction_type"));
                                    cmd.Parameters.AddWithValue("p_service_name", GetValue(row, "service_name"));
                                    cmd.Parameters.AddWithValue("p_branch_id", int.TryParse(GetValue(row, "branch_id"), out int bId) ? bId : DBNull.Value);
                                    cmd.Parameters.AddWithValue("p_address", GetValue(row, "address"));
                                    cmd.Parameters.AddWithValue("p_currency", GetValue(row, "currency"));
                                    cmd.Parameters.AddWithValue("p_contact_no", GetValue(row, "contact_no"));
                                    cmd.Parameters.AddWithValue("p_policy", GetValue(row, "policy"));
                                    cmd.Parameters.AddWithValue("p_promo_type", GetValue(row, "promo_type"));
                                    cmd.Parameters.AddWithValue("p_amount", decimal.TryParse(GetValue(row, "amount"), out decimal amt) ? amt : 0);
                                    cmd.Parameters.AddWithValue("p_is_upload", 1);
                                    cmd.Parameters.AddWithValue("p_transaction_date", DateTime.TryParse(GetValue(row, "transaction_date"), out DateTime d) ? d : DateTime.Now);

                                    var statusParam = new MySqlParameter("p_status", MySqlDbType.VarChar, 50)
                                    {
                                        Direction = ParameterDirection.Output
                                    };
                                    cmd.Parameters.Add(statusParam);

                                    await cmd.ExecuteNonQueryAsync();

                                    string resultStatus = statusParam.Value?.ToString() ?? "";
                                    if (resultStatus == "SUCCESS")
                                        insertedCount++;
                                    else if (resultStatus == "DUPLICATE")
                                        duplicateRefs.Add(refNo);
                                }
                            }

                            await transaction.CommitAsync();
                        }

                        return Ok(new
                        {
                            inserted = insertedCount,
                            duplicateCount = duplicateRefs.Count,
                            totalProcessed = validRows.Count
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Upload Failed: " + ex.Message });
            }
        }

        private string GetValue(IDictionary<string, object> row, string key)
        {
            var actualKey = row.Keys.FirstOrDefault(k => k.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (actualKey != null)
            {
                return row[actualKey]?.ToString()?.Trim() ?? "";
            }
            return "";
        }

        [HttpGet("GetUniquePromos")]
        public IActionResult GetUniquePromos()
        {
            try
            {
                using (var con = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    string query = "SELECT DISTINCT promo_type FROM registered_entries WHERE promo_type IS NOT NULL;";

                    var promoList = con.Query<string>(query).ToList();

                    var myResponse = new
                    {
                        code = 200,
                        message = "Success",
                        data = promoList
                    };

                    return Ok(myResponse);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { code = 500, message = ex.Message });
            }
        }
    }
}