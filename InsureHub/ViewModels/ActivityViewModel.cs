
namespace InsureHub.ViewModels
{
    public class ActivityViewModel
    {
        public string Title { get; set; }
            = string.Empty;

        public string Description { get; set; }
            = string.Empty;

        public string Icon { get; set; }
            = string.Empty;

        public string Color { get; set; }
            = string.Empty;

        public DateTime ActivityDate { get; set; }

        public string Controller { get; set; }
            = string.Empty;

        public string Action { get; set; }
            = string.Empty;

        public int RecordId { get; set; }
    }
}
