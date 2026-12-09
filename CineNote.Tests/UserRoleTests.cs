using CineNote.Models;

namespace CineNote.Tests;

/// <summary>
/// Разграничение ролей (день 21–22): роль администратора — служебная строка
/// «Администратор», в список выбираемых профессий не входит.
/// </summary>
public class UserRoleTests
{
    [Theory]
    [InlineData("Администратор")]
    [InlineData(" администратор ")]
    [InlineData("АДМИНИСТРАТОР")]
    public void IsAdmin_IgnoresCaseAndSpaces(string role)
    {
        Assert.True(UserRole.IsAdmin(role));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Сценарист")]
    [InlineData("Режиссёр")]
    [InlineData("Admin")]
    public void IsAdmin_ReturnsFalseForOtherRoles(string? role)
    {
        Assert.False(UserRole.IsAdmin(role));
    }

    [Theory]
    [InlineData("Сценарист", UserRole.Screenwriter)]
    [InlineData("режиссёр", UserRole.Director)]
    [InlineData("АКТЁР", UserRole.Actor)]
    [InlineData("Любитель", UserRole.Amateur)]
    [InlineData("Администратор", UserRole.Admin)]
    public void Normalize_KeepsKnownRoleInCanonicalForm(string input, string expected)
    {
        Assert.Equal(expected, UserRole.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Художник по костюмам")]
    public void Normalize_FallsBackToScreenwriterForUnknownRoles(string? input)
    {
        Assert.Equal(UserRole.Screenwriter, UserRole.Normalize(input));
    }

    [Fact]
    public void AdminRole_IsNotOfferedAsProfession()
    {
        Assert.DoesNotContain(UserRole.Admin, UserRole.All);
        Assert.Equal(4, UserRole.All.Count);
    }
}
