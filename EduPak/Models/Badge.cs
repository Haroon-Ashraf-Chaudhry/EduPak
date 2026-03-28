// Models/Badge.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Badge
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        [MaxLength(500)]
        public string IconUrl { get; set; }

        [Required]
        [MaxLength(50)]
        public string BadgeType { get; set; } // Achievement, Participation, Skill

        public int RequiredPoints { get; set; } = 0;

        // Navigation Properties
        public virtual ICollection<UserBadge> UserBadges { get; set; }
    }
}