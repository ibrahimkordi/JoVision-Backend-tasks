using System;

namespace WebApiProject.Models
{
    // أنواع الفلترة المطلوبة في Task 49
    public enum FilterType
    {
        ByModificationDate,
        ByCreationDateDescending,
        ByCreationDateAscending,
        ByOwner
    }

    // كائن الـ Metadata للملفات
    public class FileMetadata
    {
        public string FileName { get; set; } = string.Empty;
        public string Owner { get; set; } = string.Empty;
        public DateTime CreationTime { get; set; }
        public DateTime LastModificationTime { get; set; }
    }

    // الكائن المستهدف لاستقبال بيانات الفلترة عبر الـ FormData
    public class FilterRequest
    {
        public DateTime CreationDate { get; set; }
        public DateTime ModificationDate { get; set; }
        public string Owner { get; set; } = string.Empty;
        public FilterType FilterType { get; set; }
    }
}