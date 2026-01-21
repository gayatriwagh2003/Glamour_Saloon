using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using WebApplication1.Models;
using WebApplication1.Models.Dtos;
using WebApplication1.Models.DTOs;


namespace WebApplication1.Controllers
{
    [RoutePrefix("api/staff-documents")]
    public class StaffDocumentsController : ApiController
    {
        private readonly GlamoraaEntities1 db = new GlamoraaEntities1();

        private static readonly HashSet<string> AllowedExtensions = new HashSet<string>(
            new[] { ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".doc", ".docx", ".xls", ".xlsx" },
            StringComparer.OrdinalIgnoreCase);

        private const int MaxFileBytes = 10 * 1024 * 1024; // 10 MB

        // GET: api/staff-documents/{staffId}
        [HttpGet]
        [Route("{staffId:guid}")]
        public IHttpActionResult GetStaffDocuments(Guid staffId)
        {
            var exists = db.Staffs.Any(s => s.StaffId == staffId);
            if (!exists) return NotFound();

            var docs = db.Database.SqlQuery<StaffDocumentDto>(
                @"SELECT DocumentId, StaffId, DocumentName, FilePath, UploadedAt
                  FROM dbo.StaffDocuments WHERE StaffId = @p0 ORDER BY UploadedAt DESC", staffId).ToList();
            return Ok(docs);
        }

        // POST: api/staff-documents/{staffId}/upload
        [HttpPost]
        [Route("{staffId:guid}/upload")]
        public async Task<IHttpActionResult> Upload(Guid staffId)
        {
            if (!db.Staffs.Any(s => s.StaffId == staffId))
                return BadRequest("Invalid staffId.");

            if (!Request.Content.IsMimeMultipartContent())
                return BadRequest("Expected multipart/form-data.");

            var root = HttpContext.Current.Server.MapPath("~/Uploads/StaffDocuments/" + staffId + "/");
            Directory.CreateDirectory(root);

            var provider = new MultipartFormDataStreamProvider(root);
            await Request.Content.ReadAsMultipartAsync(provider);

            if (provider.FileData == null || provider.FileData.Count == 0)
                return BadRequest("No files received.");

            var saved = new List<StaffDocumentDto>();

            foreach (var fileData in provider.FileData)
            {
                var originalName = GetOriginalFileName(fileData);
                var ext = Path.GetExtension(originalName);

                if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                {
                    TryDeleteSilently(fileData.LocalFileName);
                    return BadRequest("File type not allowed.");
                }

                var fi = new FileInfo(fileData.LocalFileName);
                if (fi.Length > MaxFileBytes)
                {
                    TryDeleteSilently(fileData.LocalFileName);
                    return BadRequest("File too large (max 10 MB).");
                }

                var uniqueName = MakeSafeUniqueFileName(originalName);
                var finalPath = Path.Combine(root, uniqueName);
                File.Move(fileData.LocalFileName, finalPath);

                var virtualPath = "/Uploads/StaffDocuments/" + staffId + "/" + uniqueName;
                var id = Guid.NewGuid();
                var uploadedAt = DateTime.UtcNow;

                db.Database.ExecuteSqlCommand(
                    @"INSERT INTO dbo.StaffDocuments (DocumentId, StaffId, DocumentName, FilePath, UploadedAt)
                      VALUES (@p0, @p1, @p2, @p3, @p4)",
                    id, staffId, originalName, virtualPath, uploadedAt);

                saved.Add(new StaffDocumentDto
                {
                    DocumentId = id,
                    StaffId = staffId,
                    DocumentName = originalName,
                    FilePath = virtualPath,
                    UploadedAt = uploadedAt
                });
            }

            return Ok(saved);
        }

        // GET: api/staff-documents/download/{documentId}
        [HttpGet]
        [Route("download/{documentId:guid}")]
        public HttpResponseMessage Download(Guid documentId)
        {
            var row = db.Database.SqlQuery<StaffDocumentDto>(
                @"SELECT TOP 1 DocumentId, StaffId, DocumentName, FilePath, UploadedAt
                  FROM dbo.StaffDocuments WHERE DocumentId = @p0", documentId).FirstOrDefault();
            if (row == null)
                return Request.CreateErrorResponse(HttpStatusCode.NotFound, "Document not found");

            var absolute = HttpContext.Current.Server.MapPath(row.FilePath);
            if (!File.Exists(absolute))
                return Request.CreateErrorResponse(HttpStatusCode.Gone, "File missing on server");

            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(File.OpenRead(absolute))
            };
            resp.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            resp.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = SanitizeForHeader(row.DocumentName)
            };
            return resp;
        }

        // DELETE: api/staff-documents/{documentId}
        [HttpDelete]
        [Route("{documentId:guid}")]
        public IHttpActionResult Delete(Guid documentId)
        {
            var row = db.Database.SqlQuery<StaffDocumentDto>(
                @"SELECT TOP 1 DocumentId, StaffId, DocumentName, FilePath, UploadedAt
                  FROM dbo.StaffDocuments WHERE DocumentId = @p0", documentId).FirstOrDefault();
            if (row == null) return NotFound();

            db.Database.ExecuteSqlCommand("DELETE FROM dbo.StaffDocuments WHERE DocumentId = @p0", documentId);

            try
            {
                var absolute = HttpContext.Current.Server.MapPath(row.FilePath);
                if (File.Exists(absolute)) File.Delete(absolute);
            }
            catch { /* ignore */ }

            return Ok();
        }

        // ---------- helpers (class-level, not local functions) ----------
        private static string GetOriginalFileName(MultipartFileData file)
        {
            var name = file.Headers.ContentDisposition.FileName;
            if (string.IsNullOrEmpty(name)) return "file";
            name = name.Trim('"');
            return Path.GetFileName(name);
        }

        private static string MakeSafeUniqueFileName(string original)
        {
            var baseName = Path.GetFileNameWithoutExtension(original);
            var ext = Path.GetExtension(original);
            var safeBase = string.Concat(baseName.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-'));
            var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            return safeBase + "-" + stamp + ext;
        }

        private static string SanitizeForHeader(string filename)
        {
            return (filename ?? "document").Replace("", string.Empty).Replace("", string.Empty);
        }

        private static void TryDeleteSilently(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
