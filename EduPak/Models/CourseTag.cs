// Models/CourseTag.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class CourseTag
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Course")]
        public int CourseId { get; set; }

        [Required]
        [MaxLength(50)]
        public string TagName { get; set; }

        // Navigation Properties
        public virtual Course Course { get; set; }
    }
}