using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using EduSpark.Models;

namespace EduSpark.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        }

        // DbSets for all models
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Choice> Choices { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }
        public DbSet<Answer> Answers { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Certificate> Certificates { get; set; }
        public DbSet<UserLessonProgress> UserLessonProgress { get; set; }
        public DbSet<Discussion> Discussions { get; set; }
        public DbSet<Badge> Badges { get; set; }
        public DbSet<UserBadge> UserBadges { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<CourseTag> CourseTags { get; set; }
        public DbSet<LiveQuizSession> LiveQuizSessions { get; set; }
        public DbSet<LiveQuizParticipant> LiveQuizParticipants { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure ApplicationUser
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired();
                entity.Property(u => u.Role).HasDefaultValue("Student");
                entity.HasIndex(u => u.Email).IsUnique();
            });

            // Configure Course
            builder.Entity<Course>(entity =>
            {
                entity.HasIndex(c => c.InstructorId);
                entity.HasIndex(c => c.Category);
                entity.Property(c => c.Price).HasPrecision(10, 2);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(c => c.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.Instructor)
                      .WithMany(u => u.CoursesCreated)
                      .HasForeignKey(c => c.InstructorId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure Lesson
            builder.Entity<Lesson>(entity =>
            {
                entity.HasIndex(l => l.CourseId);
                entity.HasIndex(l => new { l.CourseId, l.Order }).IsUnique();

                entity.HasOne(l => l.Course)
                      .WithMany(c => c.Lessons)
                      .HasForeignKey(l => l.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Quiz
            builder.Entity<Quiz>(entity =>
            {
                entity.HasIndex(q => q.LessonId);

                entity.HasOne(q => q.Lesson)
                      .WithMany(l => l.Quizzes)
                      .HasForeignKey(q => q.LessonId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Question
            builder.Entity<Question>(entity =>
            {
                entity.HasIndex(q => q.QuizId);

                entity.Property(q => q.Marks).HasPrecision(5, 2);

                entity.HasOne(q => q.Quiz)
                      .WithMany(qz => qz.Questions)
                      .HasForeignKey(q => q.QuizId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Choice
            builder.Entity<Choice>(entity =>
            {
                entity.HasIndex(c => c.QuestionId);

                entity.HasOne(c => c.Question)
                      .WithMany(q => q.Choices)
                      .HasForeignKey(c => c.QuestionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure QuizAttempt
            builder.Entity<QuizAttempt>(entity =>
            {
                entity.HasIndex(qa => qa.UserId);
                entity.HasIndex(qa => qa.QuizId);
                entity.HasIndex(qa => new { qa.UserId, qa.QuizId, qa.AttemptNumber }).IsUnique();

                entity.Property(qa => qa.Score).HasPrecision(5, 2);

                entity.HasOne(qa => qa.User)
                      .WithMany(u => u.QuizAttempts)
                      .HasForeignKey(qa => qa.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(qa => qa.Quiz)
                      .WithMany(q => q.QuizAttempts)
                      .HasForeignKey(qa => qa.QuizId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Answer
            builder.Entity<Answer>(entity =>
            {
                entity.HasIndex(a => a.AttemptId);
                entity.HasIndex(a => a.QuestionId);

                entity.Property(a => a.MarksObtained).HasPrecision(5, 2);

                entity.HasOne(a => a.QuizAttempt)
                      .WithMany(qa => qa.Answers)
                      .HasForeignKey(a => a.AttemptId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Question)
                      .WithMany(q => q.Answers)
                      .HasForeignKey(a => a.QuestionId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.SelectedChoice)
                      .WithMany()
                      .HasForeignKey(a => a.SelectedChoiceId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure Enrollment
            builder.Entity<Enrollment>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.CourseId);
                entity.HasIndex(e => new { e.UserId, e.CourseId }).IsUnique();

                entity.Property(e => e.ProgressPercentage).HasPrecision(5, 2);
                entity.Property(e => e.AmountPaid).HasPrecision(10, 2);

                entity.HasOne(e => e.User)
                      .WithMany(u => u.Enrollments)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Course)
                      .WithMany(c => c.Enrollments)
                      .HasForeignKey(e => e.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Certificate
            builder.Entity<Certificate>(entity =>
            {
                entity.HasIndex(c => c.UserId);
                entity.HasIndex(c => c.CourseId);
                entity.HasIndex(c => c.CertificateNumber).IsUnique();

                entity.HasOne(c => c.User)
                      .WithMany(u => u.Certificates)
                      .HasForeignKey(c => c.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Course)
                      .WithMany(co => co.Certificates)
                      .HasForeignKey(c => c.CourseId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure UserLessonProgress
            builder.Entity<UserLessonProgress>(entity =>
            {
                entity.HasIndex(ulp => new { ulp.UserId, ulp.LessonId }).IsUnique();

                entity.HasOne(ulp => ulp.User)
                      .WithMany()
                      .HasForeignKey(ulp => ulp.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ulp => ulp.Lesson)
                      .WithMany(l => l.UserProgress)
                      .HasForeignKey(ulp => ulp.LessonId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Discussion - CRITICAL FIX (ALL RESTRICT)
            builder.Entity<Discussion>(entity =>
            {
                entity.HasIndex(d => d.UserId);
                entity.HasIndex(d => d.CourseId);
                entity.HasIndex(d => d.LessonId);
                entity.HasIndex(d => d.ParentId);

                entity.HasOne(d => d.User)
                      .WithMany(u => u.Discussions)
                      .HasForeignKey(d => d.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Course)
                      .WithMany(c => c.Discussions)
                      .HasForeignKey(d => d.CourseId)
                      .OnDelete(DeleteBehavior.Restrict); // FIXED: Changed from Cascade to Restrict

                entity.HasOne(d => d.Lesson)
                      .WithMany(l => l.Discussions)
                      .HasForeignKey(d => d.LessonId)
                      .OnDelete(DeleteBehavior.Restrict); // FIXED: Changed from Cascade to Restrict

                entity.HasOne(d => d.ParentDiscussion)
                      .WithMany(pd => pd.Replies)
                      .HasForeignKey(d => d.ParentId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure UserBadge
            builder.Entity<UserBadge>(entity =>
            {
                entity.HasIndex(ub => new { ub.UserId, ub.BadgeId }).IsUnique();

                entity.HasOne(ub => ub.User)
                      .WithMany(u => u.Badges)
                      .HasForeignKey(ub => ub.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ub => ub.Badge)
                      .WithMany(b => b.UserBadges)
                      .HasForeignKey(ub => ub.BadgeId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Notification
            builder.Entity<Notification>(entity =>
            {
                entity.HasIndex(n => n.UserId);
                entity.HasIndex(n => n.IsRead);

                entity.HasOne(n => n.User)
                      .WithMany(u => u.Notifications)
                      .HasForeignKey(n => n.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure CourseTag
            builder.Entity<CourseTag>(entity =>
            {
                entity.HasIndex(ct => ct.CourseId);
                entity.HasIndex(ct => ct.TagName);

                entity.HasOne(ct => ct.Course)
                      .WithMany(c => c.CourseTags)
                      .HasForeignKey(ct => ct.CourseId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure LiveQuizSession
            builder.Entity<LiveQuizSession>(entity =>
            {
                entity.HasIndex(lqs => lqs.QuizId);
                entity.HasIndex(lqs => lqs.InstructorId);
                entity.HasIndex(lqs => lqs.SessionCode).IsUnique();

                entity.HasOne(lqs => lqs.Quiz)
                      .WithMany()
                      .HasForeignKey(lqs => lqs.QuizId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(lqs => lqs.Instructor)
                      .WithMany()
                      .HasForeignKey(lqs => lqs.InstructorId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure LiveQuizParticipant
            builder.Entity<LiveQuizParticipant>(entity =>
            {
                entity.HasIndex(lqp => new { lqp.SessionId, lqp.UserId }).IsUnique();

                entity.HasOne(lqp => lqp.LiveQuizSession)
                      .WithMany(lqs => lqs.Participants)
                      .HasForeignKey(lqp => lqp.SessionId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(lqp => lqp.User)
                      .WithMany()
                      .HasForeignKey(lqp => lqp.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}