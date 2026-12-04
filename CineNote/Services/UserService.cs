using CineNote.Data;
using CineNote.Models;
using Microsoft.EntityFrameworkCore;

namespace CineNote.Services
{
    public class UserService
    {
        private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

        public UserService(IDbContextFactory<ApplicationDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User> AddUserAsync(User user)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }
        public async Task<bool> UpdateUserAsync(User user)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            context.Users.Update(user);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<(bool Success, string Message, User? User)> UpdateProfileAsync(
            int userId, string name, string email, string role)
        {
            name = (name ?? string.Empty).Trim();
            email = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(name))
            {
                return (false, "Имя не может быть пустым.", null);
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                return (false, "Email не может быть пустым.", null);
            }

            using var context = await _contextFactory.CreateDbContextAsync();

            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "Пользователь не найден.", null);
            }

            bool emailTaken = await context.Users
                .AnyAsync(u => u.Id != userId && u.Email.ToLower() == email);

            if (emailTaken)
            {
                return (false, "Пользователь с таким Email уже зарегистрирован.", null);
            }

            user.Name = name;
            user.Email = email;
            user.GlobalRole = UserRole.Normalize(role);

            await context.SaveChangesAsync();

            return (true, "Личные данные сохранены.", user);
        }

        public async Task<bool> UpdateAvatarAsync(int userId, string? avatarPath)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return false;
            }

            user.AvatarPath = avatarPath;
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetPasswordResetCodeAsync(int userId, string code, DateTime expiresAt)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return false;
            }

            user.PasswordResetCode = code;
            user.PasswordResetCodeExpiresAt = expiresAt;

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(
            string email, string code, string newPassword)
        {
            email = (email ?? string.Empty).Trim().ToLowerInvariant();
            code = (code ?? string.Empty).Trim();

            using var context = await _contextFactory.CreateDbContextAsync();

            var user = await context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
            if (user == null)
            {
                return (false, "Пользователь с таким Email не найден.");
            }

            if (string.IsNullOrWhiteSpace(user.PasswordResetCode) || user.PasswordResetCodeExpiresAt == null)
            {
                return (false, "Код сброса не найден. Запросите новый код.");
            }

            if (user.PasswordResetCodeExpiresAt < DateTime.UtcNow)
            {
                return (false, "Срок действия кода истёк. Запросите новый код.");
            }

            if (!string.Equals(user.PasswordResetCode, code, StringComparison.Ordinal))
            {
                return (false, "Неверный код подтверждения.");
            }

            user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.PasswordResetCode = null;
            user.PasswordResetCodeExpiresAt = null;

            await context.SaveChangesAsync();

            return (true, "Пароль успешно изменён. Теперь можно войти с новым паролем.");
        }
    }
}
