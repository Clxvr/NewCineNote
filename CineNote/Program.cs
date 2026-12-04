using CineNote.Components;
using CineNote.Data;
using CineNote.Models;
using CineNote.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.AddScoped<MovieProjectService>();
builder.Services.AddScoped<CharacterService>();
builder.Services.AddScoped<SceneService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<FeedbackService>();
builder.Services.AddScoped<ProjectShareService>();
builder.Services.AddScoped<BreakdownService>();
builder.Services.AddScoped<RuntimeCalculationService>();
builder.Services.AddScoped<ScriptExportService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<AvatarService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
