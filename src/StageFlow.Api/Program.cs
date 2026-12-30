using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StageFlow.Api.Auth;
using StageFlow.Application;
using StageFlow.Application.Artists;
using StageFlow.Application.Auth;
using StageFlow.Application.Festivals;
using StageFlow.Application.Orders;
using StageFlow.Application.Schedule;
using StageFlow.Application.Stages;
using StageFlow.Application.TicketTypes;
using StageFlow.Infrastructure;
using StageFlow.Infrastructure.Artists;
using StageFlow.Infrastructure.Festivals;
using StageFlow.Infrastructure.Identity;
using StageFlow.Infrastructure.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.Infrastructure.Schedule;
using StageFlow.Infrastructure.Stages;
using StageFlow.Infrastructure.TicketTypes;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Issuer),
        "JWT Issuer is required")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Audience),
        "JWT Audience is required")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.SigningKey),
        "JWT SigningKey is required")
    .Validate(
        options => Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
        "JWT SigningKey must be at least 32 bytes"
    )
    .Validate(
        options => options.ExpiresInMinutes > 0,
        "Expiration period should be at least 1 minute"
    )
    .ValidateOnStart();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearerOptions, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearerOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true
        };

        bearerOptions.MapInboundClaims = false;
    });

builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()));

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString);
});

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
})
.AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IPerformanceRepository, PerformanceRepository>();
builder.Services.AddScoped<CreatePerformanceService>();
builder.Services.AddScoped<GetPerformancesService>();

builder.Services.AddScoped<IUserAccountCreator, IdentityUserAccountCreator>();
builder.Services.AddScoped<RegisterUserService>();
builder.Services.AddScoped<IUserAuthenticator, IdentityUserAuthenticator>();
builder.Services.AddScoped<LoginUserService>();

builder.Services.AddScoped<IFestivalRepository, FestivalRepository>();
builder.Services.AddScoped<CreateFestivalService>();
builder.Services.AddScoped<GetFestivalService>();
builder.Services.AddScoped<UpdateFestivalService>();
builder.Services.AddScoped<ChangeFestivalStatusService>();
builder.Services.AddScoped<DeleteFestivalService>();
builder.Services.AddScoped<GetPublicFestivalsService>();

builder.Services.AddScoped<IStageRepository, StageRepository>();
builder.Services.AddScoped<CreateStageService>();
builder.Services.AddScoped<GetStagesService>();

builder.Services.AddScoped<IArtistRepository, ArtistRepository>();
builder.Services.AddScoped<CreateArtistService>();
builder.Services.AddScoped<GetArtistsService>();

builder.Services.AddScoped<ITicketTypeRepository, TicketTypeRepository>();
builder.Services.AddScoped<CreateTicketTypeService>();
builder.Services.AddScoped<GetTicketTypesService>();
builder.Services.AddScoped<GetPublicTicketTypesService>();

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<CreateOrderService>();
builder.Services.AddScoped<ConfirmOrderService>();
builder.Services.AddScoped<CancelOrderService>();
builder.Services.AddScoped<GetOrderService>();
builder.Services.AddScoped<GetMyOrdersService>();

builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<ITransactionRunner, EfTransactionRunner>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseHttpsRedirection();

app.UseCors("AllowReact");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();