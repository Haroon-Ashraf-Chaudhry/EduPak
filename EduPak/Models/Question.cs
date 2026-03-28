// Models/Question.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Question
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Quiz")]
        public int QuizId { get; set; }

        [Required]
        public string QuestionText { get; set; }

        [Required]
        [MaxLength(20)]
        public string QuestionType { get; set; } // MCQ, TrueFalse, ShortAnswer, MultipleSelect

        public string CorrectAnswer { get; set; } // For short answer questions

        public string Explanation { get; set; }

        public decimal Marks { get; set; } = 1.0M;

        public int Order { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public virtual Quiz Quiz { get; set; }
        public virtual ICollection<Choice> Choices { get; set; }
        public virtual ICollection<Answer> Answers { get; set; }
    }
}