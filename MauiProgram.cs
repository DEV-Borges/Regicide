using Microsoft.Extensions.Logging;

namespace Regicide
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<Regicide.Services.SoundService>();
            builder.Services.AddSingleton<Regicide.Services.GameSaveService>();
            builder.Services.AddSingleton<Regicide.Services.StatsService>();
            builder.Services.AddSingleton<Regicide.Services.RegicideEngine>();
            builder.Services.AddTransient<Regicide.ViewModels.GameViewModel>();
            builder.Services.AddTransient<MainPage>();

            return builder.Build();
        }
    }
}