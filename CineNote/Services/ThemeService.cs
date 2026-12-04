using Microsoft.JSInterop;

namespace CineNote.Services
{
    public class ThemeService
    {
        private const string StorageKey = "cinenote-theme";
        private readonly IJSRuntime _jsRuntime;

        public ThemeService(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public string CurrentTheme { get; private set; } = "light";

        public bool IsDark => CurrentTheme == "dark";

        public event Action? OnChange;

        public async Task InitializeAsync()
        {
            try
            {
                var stored = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);

                if (stored == "dark" || stored == "light")
                {
                    CurrentTheme = stored;
                }
                else
                {
                    // Первый визит: берём тему, которую уже применил стартовый скрипт
                    // (светлая или системная тёмная).
                    CurrentTheme = await _jsRuntime.InvokeAsync<string>("cineNoteGetTheme");
                }

                await ApplyAsync(CurrentTheme);
                NotifyStateChanged();
            }
            catch
            {
                CurrentTheme = "light";
            }
        }

        public async Task ToggleAsync()
        {
            CurrentTheme = IsDark ? "light" : "dark";
            await ApplyAsync(CurrentTheme);
            NotifyStateChanged();
        }

        private async Task ApplyAsync(string theme)
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("cineNoteSetTheme", theme);
            }
            catch
            {
                // Во время prerender JS ещё недоступен — тема применится после запуска цепи.
            }
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
