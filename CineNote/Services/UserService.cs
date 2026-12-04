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
            int userId, string name, string email)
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

            await context.SaveChangesAsync();

            return (true, "Личные данные сохранены.", user);
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(
            int userId, string currentPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                return (false, "Введите текущий пароль.");
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                return (false, "Введите новый пароль.");
            }

            using var context = await _contextFactory.CreateDbContextAsync();

            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "Пользователь не найден.");
            }

            if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.Password))
            {
                return (false, "Текущий пароль указан неверно.");
            }

            if (BCrypt.Net.BCrypt.Verify(newPassword, user.Password))
            {
                return (false, "Новый пароль должен отличаться от текущего.");
            }

            user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await context.SaveChangesAsync();

            return (true, "Пароль успешно изменён.");
        }
    }
}
