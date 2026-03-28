// Models/Choice.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Choice
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Question")]
        public int QuestionId { get; set; }

        [Required]
        [MaxLength(500)]
        public string ChoiceText { get; set; }

        public bool IsCorrect { get; set; } = false;

        public int Order { get; set; }

        // Navigation Properties
        public virtual Question Question { get; set; }
    }
}