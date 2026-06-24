using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using RaffleWebApi.Helpers;
using RaffleWebApi.Models;
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RaffleWebApi.Controllers.RaffleRegistrationEntry
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class PromoController : Controller
     
    {
        private readonly ILogger<PromoController> _logger;
        private readonly string _connStr = Connection.Instance.RaffleConnection;
        private readonly string _uploadFolder = "UploadedImages";
        public PromoController(ILogger<PromoController> logger)
        {
            _logger = logger;
        }

        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Upload([FromForm] PromoUploadDto dto)
        {
            if (dto.File == null || dto.File.Length == 0)
                return BadRequest("No file uploaded.");

     
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.File.FileName)}";
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", _uploadFolder);
            Directory.CreateDirectory(uploadDir); 

            var filePath = Path.Combine(uploadDir, fileName);
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.File.CopyToAsync(stream);
            }

            var imagePath = Path.Combine(_uploadFolder, fileName).Replace("\\", "/");


           
            using var con = new MySqlConnection(_connStr);
            await con.ExecuteAsync(Queries.Instance.insert_promo_criteria,
                new
                {
                    p_service = dto.Service,
                    p_caption = dto.Caption,
                    p_description = dto.Description,
                    p_image_path = imagePath
                },
                commandType: CommandType.StoredProcedure);

            return Ok(new
            {
                message = "Uploaded successfully",
                file = fileName,
                caption = dto.Caption,
                description = dto.Description,
                service = dto.Service
            });

        }

        [HttpPost("upload-json")]
        public async Task<IActionResult> UploadJson([FromBody] PromoJsonDto dto)
        {
            _logger.LogInformation("UploadJson endpoint called. Service: {Service}, FileName: {FileName}", dto.Service, dto.FileName);

            if (string.IsNullOrEmpty(dto.Base64File))
            {
                _logger.LogWarning("UploadJson aborted: Base64File payload is empty.");
                return BadRequest("No file asset payload provided.");
            }

            var base64Data = dto.Base64File;
            if (base64Data.Contains(","))
            {
                base64Data = base64Data.Split(',')[1];
            }

            byte[] fileBytes;
            try
            {
                fileBytes = Convert.FromBase64String(base64Data);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "UploadJson failed: Base64 string formatting is invalid.");
                return BadRequest("Invalid Base64 string formatting.");
            }

            var ext = !string.IsNullOrEmpty(dto.FileName) ? Path.GetExtension(dto.FileName) : ".png";
            var fileName = $"{Guid.NewGuid()}{ext}";

            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", _uploadFolder);
            var filePath = Path.Combine(uploadDir, fileName);

            try
            {
                _logger.LogInformation("Attempting to write file to disk: {FilePath}", filePath);
                Directory.CreateDirectory(uploadDir);
                using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                {
                    await stream.WriteAsync(fileBytes, 0, fileBytes.Length);
                    await stream.FlushAsync();
                }
                _logger.LogInformation("File successfully written to disk.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UploadJson failed during file I/O operations at path: {FilePath}", filePath);
                throw; // Rethrow to let global exception handler catch it, or return StatusCode(500)
            }

            var imagePath = Path.Combine(_uploadFolder, fileName).Replace("\\", "/");

            try
            {
                _logger.LogInformation("Attempting database insert for Promo Criteria.");
                using var con = new MySqlConnection(_connStr);

                // NOTE: Logging parameters safely. Do not log huge Base64 strings.
                var createdId = await con.QueryFirstOrDefaultAsync<int>(
                     Queries.Instance.insert_promo_criteria,
                     new
                     {
                         p_service = dto.Service,
                         p_caption = dto.Caption,
                         p_description = dto.Description,
                         p_image_path = imagePath
                     },
                     commandType: CommandType.StoredProcedure);

                _logger.LogInformation("Database insert successful. Created ID: {CreatedId}", createdId);

                return Ok(new
                {
                    id = createdId,
                    message = "Uploaded successfully via JSON",
                    file = fileName,
                    caption = dto.Caption,
                    description = dto.Description,
                    service = dto.Service
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UploadJson failed during database stored procedure execution. Connection string used: {ConnStr}", _connStr);
                throw;
            }
        }

        [HttpPost("edit-json/{id}")]
        public async Task<IActionResult> EditJson(int id, [FromBody] PromoJsonDto dto)
        {
            _logger.LogInformation("EditJson endpoint called for ID: {Id}. Service: {Service}", id, dto.Service);

            try
            {
                using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
                {
                    _logger.LogInformation("Fetching existing promo record for ID: {Id}", id);
                    var existing = await raffleCon.QueryFirstOrDefaultAsync<PromoUpload>(
                        @"SELECT id, image_path AS ImagePath FROM promo_upload WHERE id = @id", new { id });

                    if (existing == null)
                    {
                        _logger.LogWarning("EditJson aborted: Promo record with ID {Id} not found in database.", id);
                        return NotFound(new { message = "Promo target record not found" });
                    }

                    string imagePath = existing.ImagePath;

                    if (!string.IsNullOrEmpty(dto.Base64File))
                    {
                        _logger.LogInformation("New file payload detected for ID: {Id}. Processing replacement.", id);
                        var base64Data = dto.Base64File;
                        if (base64Data.Contains(","))
                        {
                            base64Data = base64Data.Split(',')[1];
                        }

                        byte[] fileBytes;
                        try
                        {
                            fileBytes = Convert.FromBase64String(base64Data);
                        }
                        catch (FormatException ex)
                        {
                            _logger.LogError(ex, "EditJson failed: Invalid Base64 format for replacement file on ID: {Id}", id);
                            return BadRequest("Invalid Base64 string formatting on file update.");
                        }

                        var ext = !string.IsNullOrEmpty(dto.FileName) ? Path.GetExtension(dto.FileName) : ".png";
                        var fileName = $"{Guid.NewGuid()}{ext}";

                        var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", _uploadFolder);
                        var filePath = Path.Combine(uploadDir, fileName);

                        try
                        {
                            _logger.LogInformation("Writing replacement file to: {FilePath}", filePath);
                            Directory.CreateDirectory(uploadDir);
                            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                            {
                                await stream.WriteAsync(fileBytes, 0, fileBytes.Length);
                                await stream.FlushAsync();
                            }

                            imagePath = Path.Combine(_uploadFolder, fileName).Replace("\\", "/");
                            _logger.LogInformation("New file written successfully. New Path: {ImagePath}", imagePath);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "EditJson failed while writing new file to disk for ID: {Id}", id);
                            throw;
                        }

                        // Try to delete old file
                        if (!string.IsNullOrEmpty(existing.ImagePath))
                        {
                            // 1. Replace slashes to match the OS current directory separator
                            var normalizedPath = existing.ImagePath.Replace("/", Path.DirectorySeparatorChar.ToString());

                            // 2. CRITICAL FIX: Trim any leading slashes so Path.Combine doesn't drop "wwwroot"
                            normalizedPath = normalizedPath.TrimStart(Path.DirectorySeparatorChar);

                            // 3. Securely combine the path
                            var oldFile = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", normalizedPath);

                            try
                            {
                                if (System.IO.File.Exists(oldFile))
                                {
                                    _logger.LogInformation("Deleting old file from disk: {OldFile}", oldFile);
                                    System.IO.File.Delete(oldFile);
                                }
                                else
                                {
                                    _logger.LogWarning("Old file path resolved but file does not exist on disk: {OldFile}", oldFile);
                                }
                            }
                            catch (Exception ex)
                            {
                                // Log as warning because failing to delete an old image shouldn't completely break the DB update execution
                                _logger.LogWarning(ex, "Failed to delete old file from disk at {OldFile}, but proceeding with DB update.", oldFile);
                            }
                        }
                    }

                    _logger.LogInformation("Updating database record for ID: {Id}", id);
                    await raffleCon.ExecuteAsync(
                        @"UPDATE promo_upload
                          SET caption = @caption,
                              image_path = @imagePath,
                              description = @description,
                              service = @service
                          WHERE id = @id",
                        new
                        {
                            caption = dto.Caption,
                            imagePath,
                            description = dto.Description,
                            service = dto.Service,
                            id
                        });

                    _logger.LogInformation("EditJson executed successfully for ID: {Id}", id);
                    return Ok(new { message = "Promo updated successfully via JSON." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EditJson encountered a critical error processing ID: {Id}", id);
                throw;
            }
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllPosts()
        {
            using var con = new MySqlConnection(_connStr);
            var posts = await con.QueryAsync(Queries.Instance.get_promo_criteria, commandType: CommandType.StoredProcedure);
            return Ok(posts);

        }


        [HttpPost("edit/{id}")]
        public async Task<IActionResult> Edit(int id, [FromForm] PromoUploadDto dto)
        {
            using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                var existing = await raffleCon.QueryFirstOrDefaultAsync<PromoUpload>(
                      @"SELECT id,
                             caption,
                             description,
                             image_path AS ImagePath,
                             service,
                             created_at AS CreatedAt
                      FROM promo_upload
                      WHERE id = @id",
                      new { id });

                if (existing == null)
                    return NotFound(new { message = "Promo not found" });

                string imagePath = existing.ImagePath;

                if (dto.File != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.File.FileName)}";

            
                    var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", _uploadFolder);
                    Directory.CreateDirectory(uploadDir);

                    var filePath = Path.Combine(uploadDir, fileName);

                    await using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await dto.File.CopyToAsync(stream);
                    }

              
                    imagePath = Path.Combine(_uploadFolder, fileName).Replace("\\", "/");

                
                    if (!string.IsNullOrEmpty(existing.ImagePath))
                    {
                        var oldFile = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existing.ImagePath);
                        if (System.IO.File.Exists(oldFile))
                        {
                            System.IO.File.Delete(oldFile);
                        }
                    }
                }

                await raffleCon.ExecuteAsync(
                  @"UPDATE promo_upload
                      SET caption = @caption,
                          image_path = @imagePath,
                          description = @description,
                          service = @service
                      WHERE id = @id",
          new
          {
              caption = dto.Caption,
              imagePath,
              description = dto.Description,
              service = dto.Service,
              id
          });

                return Ok(new { message = "Promo updated successfully." });
            }
        }


        [HttpPost("edit-text/{id}")]
        public async Task<IActionResult> EditTextOnly(int id, [FromBody] PromoTextUpdateDto dto)
        {
            using (var raffleCon = new MySqlConnection(Connection.Instance.RaffleConnection))
            {
                var existing = await raffleCon.QueryFirstOrDefaultAsync<PromoUpload>(
                    @"SELECT id FROM promo_upload WHERE id = @id", new { id });

                if (existing == null)
                    return NotFound(new { message = "Promo not found" });

                await raffleCon.ExecuteAsync(
                    @"UPDATE promo_upload
              SET caption = @caption,
                  description = @description,
                  service = @service
              WHERE id = @id",
                    new
                    {
                        caption = dto.Caption,
                        description = dto.Description,
                        service = dto.Service,
                        id
                    });

                return Ok(new { message = "Promo text fields updated successfully via JSON." });
            }
        }

        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> DeletePost(int id)
        {
            using var con = new MySqlConnection(_connStr);

            var post = await con.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM promo_upload WHERE id = @id", new { id });
            if (post == null)
                return NotFound("Post not found.");


            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", post.image_path);
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);


            await con.ExecuteAsync("DELETE FROM promo_upload WHERE id = @id", new { id });

            return Ok(new { message = "Post deleted successfully." });
        }

    }
}
