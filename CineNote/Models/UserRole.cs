namespace CineNote.Models
{
    public static class UserRole
    {
        public const string Screenwriter = "Сценарист";
        public const string Director = "Режиссёр";
        public const string Actor = "Актёр";
        public const string Amateur = "Любитель";

        /// <summary>Служебная роль администратора. В список выбираемых профессий не входит.</summary>
        public const string Admin = "Администратор";

        public static readonly IReadOnlyList<string> All = new[]
        {
            Screenwriter,
            Director,
            Actor,
            Amateur
        };

        public static bool IsAdmin(string? role)
        {
            return string.Equals(role?.Trim(), Admin, StringComparison.OrdinalIgnoreCase);
        }

        public static string Normalize(string? role)
        {
            if (IsAdmin(role))
            {
                return Admin;
            }

            return All.FirstOrDefault(r =>
                string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? Screenwriter;
        }
    }
}
