using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CineNote.Models
{
    [Table("project_invitations")]
    public class ProjectInvitation
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("movie_project_id")]
        public int MovieProjectId { get; set; }

        public MovieProject? MovieProject { get; set; }

        [Required]
        [Column("invited_user_id")]
        public int InvitedUserId { get; set; }

        [ForeignKey("InvitedUserId")]
        public User? InvitedUser { get; set; }

        [Required]
        [Column("invited_by_user_id")]
        public int InvitedByUserId { get; set; }

        [ForeignKey("InvitedByUserId")]
        public User? InvitedByUser { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("access_level")]
        public string AccessLevel { get; set; } = ProjectAccessLevel.Viewer;

        [Required]
        [MaxLength(20)]
        [Column("status")]
        public string Status { get; set; } = ProjectInvitationStatus.Pending;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("responded_at")]
        public DateTime? RespondedAt { get; set; }
    }

    public static class ProjectInvitationStatus
    {
        public const string Pending = "Pending";
        public const string Accepted = "Accepted";
        public const string Declined = "Declined";
        public const string Cancelled = "Cancelled";

        public static string ToDisplayName(string status) => status switch
        {
            Pending => "Ожидает подтверждения",
            Accepted => "Принято",
            Declined => "Отклонено",
            Cancelled => "Отменено",
            _ => status
        };

        public static string ToBadgeClass(string status) => status switch
        {
            Pending => "bg-warning-subtle text-dark border border-warning-subtle",
            Accepted => "bg-success-subtle text-success border border-success-subtle",
            Declined => "bg-danger-subtle text-danger border border-danger-subtle",
            Cancelled => "bg-secondary-subtle text-secondary border border-secondary-subtle",
            _ => "bg-light text-dark border"
        };
    }
}
