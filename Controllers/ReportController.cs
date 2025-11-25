using Microsoft.AspNetCore.Mvc;
using Metropark.Models;
using System.Data.SqlClient;
using System.IO;

namespace Metropark.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly string connectionString = "Server=.;Database=Metropark1DB;User Id=sa;Password=1234;";
        private readonly string basePath = @"C:\new";

        public ReportController()
        {
            System.IO.Directory.CreateDirectory(basePath);
        }

        [HttpPost("SendReport")]
        public IActionResult SendReport([FromBody] MetroparkReportRequest request)
        {
            var si = request.Sender;
            var ri = request.Report;
            var images = request.Images;
            var videos = request.Videos;

            // אימות
            if (si.SenderId != "ext123" || si.ApiKey != "secret")
                return BadRequest("שגיאת הרשאות");

            // בדיקה
            if (string.IsNullOrEmpty(ri.PlateNumber) ||
                string.IsNullOrEmpty(ri.ViolationType) ||
                string.IsNullOrEmpty(ri.StreetId))
                return BadRequest("חסרים נתונים קריטיים");

            string reportId = Guid.NewGuid().ToString();

            // DB
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        
                        if (!ExistsInTable(connection, transaction, "Violations", ri.ViolationType))
                            return BadRequest("שגיאה בהמרת הנתונים - עבירה לא קיימת");

                        if (!ExistsInTable(connection, transaction, "Streets", ri.StreetId))
                            return BadRequest("שגיאה בהמרת הנתונים - רחוב לא קיים");

                        var insertReportCmd = new SqlCommand(@"
                            INSERT INTO Reports 
                            (ReportID, PlateNumber, ViolationType, StreetId, Amount, StartDateTime, EndDateTime, ViolationDateTime, FreeTextNote, ImageCount, VideoCount)
                            VALUES (@ReportID, @PlateNumber, @ViolationType, @StreetId, @Amount, @StartDateTime, @EndDateTime, @ViolationDateTime, @FreeTextNote, @ImageCount, @VideoCount)",
                            connection, transaction);
                        
                        // פרטי הדוח
                        insertReportCmd.Parameters.AddWithValue("@ReportID", reportId);
                        insertReportCmd.Parameters.AddWithValue("@PlateNumber", ri.PlateNumber);
                        insertReportCmd.Parameters.AddWithValue("@ViolationType", ri.ViolationType);
                        insertReportCmd.Parameters.AddWithValue("@StreetId", ri.StreetId);
                        insertReportCmd.Parameters.AddWithValue("@Amount", ri.Amount);
                        insertReportCmd.Parameters.AddWithValue("@StartDateTime", ri.StartDateTime);
                        insertReportCmd.Parameters.AddWithValue("@EndDateTime", ri.EndDateTime);
                        insertReportCmd.Parameters.AddWithValue("@ViolationDateTime", ri.ViolationDateTime);
                        insertReportCmd.Parameters.AddWithValue("@FreeTextNote", ri.FreeTextNote ?? string.Empty);
                        insertReportCmd.Parameters.AddWithValue("@ImageCount", images.Length);
                        insertReportCmd.Parameters.AddWithValue("@VideoCount", videos.Length);

                        insertReportCmd.ExecuteNonQuery();


                        if (!Directory.Exists(basePath))
                            Directory.CreateDirectory(basePath);

                        int imgIndex = 1;
                        foreach (var img in images)
                        {
                            string imageFileName = $"{reportId}_img{imgIndex}.jpg";
                            string imagePath = Path.Combine(basePath, imageFileName);

                            try
                            {
                                byte[] bytes = Convert.FromBase64String(img.Base64);
                                File.WriteAllBytes(imagePath, bytes);

                                // שמירת DB
                                var cmdImg = new SqlCommand(@"
                                    INSERT INTO Images (ReportID, FileName, Type, Path)
                                    VALUES (@ReportID, @FileName, @Type, @Path)",
                                    connection, transaction);
                                cmdImg.Parameters.AddWithValue("@ReportID", reportId);
                                cmdImg.Parameters.AddWithValue("@FileName", imageFileName);
                                cmdImg.Parameters.AddWithValue("@Type", img.Type ?? "Unknown");
                                cmdImg.Parameters.AddWithValue("@Path", imagePath);
                                cmdImg.ExecuteNonQuery();

                                imgIndex++;
                            }
                            // אם יש כשל
                            catch
                            {
                                transaction.Rollback();
                                if (File.Exists(imagePath)) File.Delete(imagePath);
                                return BadRequest($"שמירת התמונה נכשלה: {img.FileName}");
                            }
                        }

                        // קבצי הווידאו
                        int vidIndex = 1;
                        foreach (var vid in videos)
                        {
                            string videoFileName = $"{reportId}_{vid.FileName}";
                            string videoPath = Path.Combine(basePath, videoFileName);

                            try
                            {
                                byte[] bytes = Convert.FromBase64String(vid.Base64);
                                File.WriteAllBytes(videoPath, bytes);

                                var cmdVid = new SqlCommand(@"
                                    INSERT INTO Videos (ReportID, FileName, URL, Duration, SequenceNumber)
                                    VALUES (@ReportID, @FileName, @URL, @Duration, @SequenceNumber)",
                                    connection, transaction);
                                cmdVid.Parameters.AddWithValue("@ReportID", reportId);
                                cmdVid.Parameters.AddWithValue("@FileName", videoFileName);
                                cmdVid.Parameters.AddWithValue("@URL", videoPath);
                                cmdVid.Parameters.AddWithValue("@Duration", vid.Duration);
                                cmdVid.Parameters.AddWithValue("@SequenceNumber", vidIndex);
                                cmdVid.ExecuteNonQuery();

                                vidIndex++;
                            }
                            // אם אחת התמונה נכשלת
                            catch
                            {
                                transaction.Rollback();
                                if (File.Exists(videoPath)) File.Delete(videoPath);
                                return BadRequest($"שמירת הוידאו נכשלה: {vid.FileName}");
                            }
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return BadRequest("שגיאה בקליטת הדוח: " + ex.Message);
                    }
                }
            }

            return Ok("הדוח נקלט בהצלחה");
        }

       
        private bool ExistsInTable(SqlConnection connection, SqlTransaction transaction, string tableName, object value)
        {
            var cmd = new SqlCommand($"SELECT COUNT(*) FROM {tableName} WHERE Id = @Value", connection, transaction);
            cmd.Parameters.AddWithValue("@Value", value);
            int count = (int)cmd.ExecuteScalar();
            return count > 0;
        }
    }
}
