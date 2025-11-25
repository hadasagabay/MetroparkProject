namespace Metropark.Models
{
	public class MetroparkReportRequest
	{
		public SenderInfo Sender { get; set; }
		public ReportInfo Report { get; set; }
		public ImageFile[] Images { get; set; }
		public VideoFile[] Videos { get; set; }
	}
}
