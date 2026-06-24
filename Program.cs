using log4net.Config;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.FileProviders;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
XmlConfigurator.Configure(new FileInfo("log4net.config"));

builder.Services.AddControllers();

// Add CronJob
builder.Services.AddCronJob<SyncCronJob>(c =>
{
    c.TimeZoneInfo = TimeZoneInfo.Local;
    c.CronExpression = "0 0 * * 0"; // every Sunday at 12:00 AM
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMultipleOrigins", corsBuilder =>
    {
        corsBuilder.WithOrigins(
            "https://mlraffleweb.mlhuillier.com",
            "https://mlhuillier.com",
            "https://raffle.mlhuillier.net",
            "https://raffle.mlhuillier.com",
            "https://kagura.mlhuillier.net",
            "https://kadita.mlhuillier.net",
            "https://selena.mlhuillier.net",
            "https://jawhead.mlhuillier.net",
            "https://dev-raffle-registration-376318511165.asia-southeast1.run.app",
            "https://obsidia.mlhuillier.net",
            "https://tomborde.mlhuillier.net",
            "https://nana.mlhuillier.com",
            "http://localhost:5174"
        )
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = true;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey!)
            )
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ModuleAccess", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("ModuleUser", "Admin");
    });
});

var app = builder.Build();

app.UseStaticFiles();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(exceptionHandlerPathFeature?.Error, "Unhandled exception occurred");

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("{\"code\":500,\"message\":\"An unexpected error occurred. Please try again later.\"}");
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//localhost:5173
app.UseRouting();

app.UseCors("AllowMultipleOrigins");

app.UseHttpsRedirection();
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();