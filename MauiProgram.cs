using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace Reverie;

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
			});

		builder.Services.AddMauiBlazorWebView();
        builder.Services.AddAuthorizationCore();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif
        
        // Database Setup
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "reverie.db");
        builder.Services.AddDbContext<Reverie.Data.AppDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        // Ensure DB Created
        using var scope = builder.Services.BuildServiceProvider().CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Reverie.Data.AppDbContext>();
        db.Database.EnsureCreated();
            
        builder.Services.AddScoped<Reverie.Services.IJournalService, Reverie.Services.JournalService>();
        builder.Services.AddScoped<Reverie.Services.AuthService>();
        builder.Services.AddScoped<Reverie.Services.ExportService>();
        builder.Services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, Reverie.Services.SimpleAuthStateProvider>();

		return builder.Build();
	}
}
