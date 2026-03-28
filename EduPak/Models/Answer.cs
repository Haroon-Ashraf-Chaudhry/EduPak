// Models/Answer.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Answer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("QuizAttempt")]
        public int AttemptId { get; set; }

        [Required]
        [ForeignKey("Question")]
        public int QuestionId { get; set; }

        [ForeignKey("SelectedChoice")]
        public int? SelectedChoiceId { get; set; }

        public string AnswerText { get; set; }

        public bool IsCorrect { get; set; } = false;

        public decimal MarksObtained { get; set; } = 0;

        [DataType(DataType.DateTime)]
        public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual QuizAttempt QuizAttempt { get; set; }
        public virtual Question Question { get; set; }
        public virtual Choice SelectedChoice { get; set; }
    }
}