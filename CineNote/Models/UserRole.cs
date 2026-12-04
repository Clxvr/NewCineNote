namespace CineNote.Models
{
    public static class UserRole
    {
        public const string Screenwriter = "Сценарист";
        public const string Director = "Режиссёр";
        public const string Actor = "Актёр";
        public const string Amateur = "Любитель";

        public static readonly IReadOnlyList<string> All = new[]
        {
            Screenwriter,
            Director,
            Actor,
            Amateur
        };

        public static string Normalize(string? role)
        {
            return All.FirstOrDefault(r =>
                string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? Screenwriter;
        }
    }
}
