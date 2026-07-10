using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using WebApiProject.Models;

namespace WebApiProject.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class FilesController : ControllerBase
    {
        private readonly string _uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedImages");

        public FilesController()
        {
            if (!Directory.Exists(_uploadFolder))
            {
                Directory.CreateDirectory(_uploadFolder);
            }
        }

        // 1. Create: /Files/Create (Task 47)
        [HttpPost("Create")]
        public IActionResult CreateFile([FromForm] IFormFile file, [FromForm] string owner)
        {
            try
            {
                if (file == null || file.Length == 0 || string.IsNullOrWhiteSpace(owner))
                    return BadRequest("Missing file or owner details.");

                if (Path.GetExtension(file.FileName).ToLower() != ".jpg")
                    return BadRequest("Only JPG images are supported.");

                string filePath = Path.Combine(_uploadFolder, file.FileName);
                string metadataPath = Path.Combine(_uploadFolder, Path.GetFileNameWithoutExtension(file.FileName) + ".json");

                if (System.IO.File.Exists(filePath))
                    return BadRequest("File already exists.");

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                var metadata = new FileMetadata
                {
                    FileName = file.FileName,
                    Owner = owner,
                    CreationTime = DateTime.UtcNow,
                    LastModificationTime = DateTime.UtcNow
                };

                System.IO.File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));
                return Ok("Created");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 2. Delete: /Files/Delete (Task 47)
        [HttpGet("Delete")]
        public IActionResult DeleteFile([FromQuery] string fileName, [FromQuery] string fileOwner)
        {
            try
            {
                string filePath = Path.Combine(_uploadFolder, fileName);
                string metadataPath = Path.Combine(_uploadFolder, Path.GetFileNameWithoutExtension(fileName) + ".json");

                if (!System.IO.File.Exists(filePath) || !System.IO.File.Exists(metadataPath))
                    return BadRequest("File or metadata not found.");

                var metadata = JsonSerializer.Deserialize<FileMetadata>(System.IO.File.ReadAllText(metadataPath));
                if (metadata == null || metadata.Owner != fileOwner)
                    return StatusCode(403, "Forbidden: Owner mismatch.");

                System.IO.File.Delete(filePath);
                System.IO.File.Delete(metadataPath);
                return Ok("Deleted");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 3. Update: /Files/Update (Task 48)
        [HttpPost("Update")]
        public IActionResult UpdateFile([FromForm] IFormFile file, [FromForm] string owner)
        {
            try
            {
                string filePath = Path.Combine(_uploadFolder, file.FileName);
                string metadataPath = Path.Combine(_uploadFolder, Path.GetFileNameWithoutExtension(file.FileName) + ".json");

                if (!System.IO.File.Exists(filePath))
                    return BadRequest("Update cannot be used to create new images.");

                var metadata = JsonSerializer.Deserialize<FileMetadata>(System.IO.File.ReadAllText(metadataPath));
                if (metadata == null || metadata.Owner != owner)
                    return StatusCode(403, "Forbidden: Owner mismatch.");

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                metadata.LastModificationTime = DateTime.UtcNow;
                System.IO.File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));
                return Ok("Ok");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 4. Retrieve: /Files/Retrieve (Task 48)
        [HttpGet("Retrieve")]
        public IActionResult RetrieveFile([FromQuery] string fileName, [FromQuery] string fileOwner)
        {
            try
            {
                string filePath = Path.Combine(_uploadFolder, fileName);
                string metadataPath = Path.Combine(_uploadFolder, Path.GetFileNameWithoutExtension(fileName) + ".json");

                if (!System.IO.File.Exists(filePath))
                    return NotFound("File not found.");

                var metadata = JsonSerializer.Deserialize<FileMetadata>(System.IO.File.ReadAllText(metadataPath));
                if (metadata == null || metadata.Owner != fileOwner)
                    return StatusCode(403, "Forbidden: Owner mismatch.");

                var bytes = System.IO.File.ReadAllBytes(filePath);
                return File(bytes, "image/jpeg", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 5. Filter: /Files/Filter (Task 49 using LINQ)
        [HttpPost("Filter")]
        public IActionResult FilterFiles([FromForm] FilterRequest request)
        {
            try
            {
                var allMetadataFiles = Directory.GetFiles(_uploadFolder, "*.json");
                var list = new List<FileMetadata>();

                foreach (var file in allMetadataFiles)
                {
                    var meta = JsonSerializer.Deserialize<FileMetadata>(System.IO.File.ReadAllText(file));
                    if (meta != null) list.Add(meta);
                }

                IEnumerable<FileMetadata> result = request.FilterType switch
                {
                    FilterType.ByModificationDate => list.Where(f => f.LastModificationTime < request.ModificationDate),
                    FilterType.ByCreationDateDescending => list.Where(f => f.CreationTime > request.CreationDate).OrderByDescending(f => f.CreationTime),
                    FilterType.ByCreationDateAscending => list.Where(f => f.CreationTime > request.CreationDate).OrderBy(f => f.CreationTime),
                    FilterType.ByOwner => list.Where(f => f.Owner.Equals(request.Owner, StringComparison.OrdinalIgnoreCase)),
                    _ => null
                };

                if (result == null) return BadRequest("Invalid FilterType.");
                
                var responseData = result.Select(f => new { f.FileName, f.Owner });
                return Ok(responseData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 6. TransferOwnership: /Files/TransferOwnership (Task 49)
        [HttpGet("TransferOwnership")]
        public IActionResult TransferOwnership([FromQuery] string oldOwner, [FromQuery] string newOwner)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(oldOwner) || string.IsNullOrWhiteSpace(newOwner))
                    return BadRequest("Missing owner information.");

                var allMetadataFiles = Directory.GetFiles(_uploadFolder, "*.json");
                var updatedList = new List<object>();

                foreach (var file in allMetadataFiles)
                {
                    var meta = JsonSerializer.Deserialize<FileMetadata>(System.IO.File.ReadAllText(file));
                    if (meta != null)
                    {
                        if (meta.Owner.Equals(oldOwner, StringComparison.OrdinalIgnoreCase))
                        {
                            meta.Owner = newOwner;
                            meta.LastModificationTime = DateTime.UtcNow;
                            System.IO.File.WriteAllText(file, JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }));
                        }

                        if (meta.Owner.Equals(newOwner, StringComparison.OrdinalIgnoreCase))
                        {
                            updatedList.Add(new { meta.FileName, meta.Owner });
                        }
                    }
                }

                return Ok(updatedList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}