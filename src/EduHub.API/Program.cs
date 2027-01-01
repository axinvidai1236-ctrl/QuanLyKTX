using EduHub.API.Extensions;
using EduHub.API.Middleware;
using EduHub.API.Services;
using EduHub.Application.Interfaces;
using EduHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduHub API - Quản lý Ký túc xá",
        Version = "v1",
        Description = "Backend API quản lý ký túc xá (PostgreSQL + EF Core)."
    });
    options.AddEduHubBearerSecurity();
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditActor, HttpContextAuditActor>();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();

builder.Services.AddDbContext<EduHubDbContext>((sp, opt) =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
       .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));

builder.Services.AddScoped<IEduHubDbContext>(sp => sp.GetRequiredService<EduHubDbContext>());
builder.Services.AddEduHubAuth(builder.Configuration);

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("frontend", p => p
        .WithOrigins("http://localhost:5173", "http://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "EduHub API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Chạy seed dữ liệu mẫu idempotent khi khởi động (không làm sập app nếu DB tạm thời chưa bật)
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<EduHubDbContext>();
        await DbInitializer.SeedAsync(db, logger);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Không thể chạy seed dữ liệu mẫu lúc khởi động. Kiểm tra PostgreSQL và endpoint /health.");
    }
}

app.MapGet("/", () => Results.Ok(new
{
    name = "EduHub.API",
    swagger = "/swagger",
    openApi = "/openapi/v1.json",
    health = "/health",
    endpoints = new[]
    {
        "/health",
        "/swagger",
        "/api/catalog/cau-hinh-he-thong",
        "/api/catalog/nguoi-dung",
        "/api/catalog/ho-so-sinh-vien",
        "/api/catalog/toa-nha",
        "/api/catalog/tang",
        "/api/catalog/phong",
        "/api/catalog/phong-trong",
        "/api/catalog/giuong",
        "/api/catalog/don-dang-ky",
        "/api/catalog/phan-bo-o",
        "/api/catalog/hop-dong",
        "/api/catalog/chi-so-dien-nuoc",
        "/api/catalog/hoa-don",
        "/api/catalog/thanh-toan",
        "/api/catalog/yeu-cau-sua-chua",
        "/api/catalog/yeu-cau-chuyen-phong",
        "/api/catalog/thong-bao",
        "/api/catalog/khach-tham",
        "/api/catalog/nhat-ky-ra-vao",
        "/api/catalog/nhat-ky-he-thong"
    }
}));

app.MapGet("/health", async (EduHubDbContext db) =>
{
    try
    {
        await db.Database.OpenConnectionAsync();
        await db.Database.CloseConnectionAsync();
        return Results.Ok(new
        {
            status = "ok",
            database = db.Database.GetDbConnection().Database,
            timeUtc = DateTimeOffset.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            status = "db_unreachable",
            database = db.Database.GetDbConnection().Database,
            error = ex.Message,
            timeUtc = DateTimeOffset.UtcNow
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
