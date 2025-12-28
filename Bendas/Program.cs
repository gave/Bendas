using Bendas.Data;
using Bendas.Hubs;
using Bendas.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using static Bendas.Data.TournamentContext;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization(options =>
{
	options.ResourcesPath = "Resources";
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<TournamentContext>(options =>
    options.UseSqlite("Data Source=tournament.db"));
builder.Services.AddScoped<SwissService>();
builder.Services.AddSignalR();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
	.AddCookie(options =>
	{
		options.LoginPath = "/Account/Login";
		options.AccessDeniedPath = "/Account/Denied";
	});

builder.Services.AddControllersWithViews()
	.AddViewLocalization()
	.AddDataAnnotationsLocalization();

builder.Services.AddAuthorization();

var app = builder.Build();

var supportedCultures = new[]
{
	new CultureInfo("cs"),
	new CultureInfo("en")
};



// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<TournamentContext>();
	DbSeeder.Seed(db);
}

app.UseRequestLocalization(new RequestLocalizationOptions
{
	DefaultRequestCulture = new RequestCulture("cs"),
	SupportedCultures = supportedCultures,
	SupportedUICultures = supportedCultures
});
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();


app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Tournament}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<TournamentHub>("/tournamentHub");

app.Run();
