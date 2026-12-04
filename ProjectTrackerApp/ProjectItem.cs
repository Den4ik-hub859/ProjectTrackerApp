using System;

namespace ProjectTrackerApp
{
    public class ProjectItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string StatusName { get; set; }
        public string StartDateFormatted { get; set; }
        public string ManagerFio { get; set; }
        public string ImageFullPath { get; set; }
        public string DaysToDeadlineText { get; set; }
        public string TasksCountLabel { get; set; }
        public string CardBackgroundHex { get; set; }
    }
}