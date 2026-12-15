using EduHub.Application.Interfaces;
using EduHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<EduHubDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IEduHubDbContext>(sp => sp.GetRequiredService<EduHubDbContext>());

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("frontend", p => p
        .WithOrigins("http://localhost:5173", "http://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("frontend");
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    name = "EduHub.API",
    endpoints = new[]
    {
        "/health",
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
        return Results.Ok(new
        {
            status = "db_unreachable",
            database = db.Database.GetDbConnection().Database,
            error = ex.Message,
            timeUtc = DateTimeOffset.UtcNow
        });
    }
});

app.Run();
