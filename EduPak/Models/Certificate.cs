// Models/Certificate.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Certificate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("User")]
        public string UserId { get; set; }

        [Required]
        [ForeignKey("Course")]
        public int CourseId { get; set; }

        [Required]
        [MaxLength(100)]
        public string CertificateNumber { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string PdfUrl { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? ExpiryDate { get; set; }

        public bool IsVerified { get; set; } = true;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual Course Course { get; set; }
    }
}