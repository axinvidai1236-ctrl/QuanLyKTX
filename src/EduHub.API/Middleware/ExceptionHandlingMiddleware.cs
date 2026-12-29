using System.Text.Json;
using EduHub.Application.DTOs.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduHub.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogError(ex, "Unhandled exception after response started.");
            throw ex;
        }

        var (status, title, message) = MapException(ex);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(ex, "Unhandled server error: {Message}", ex.Message);
        }
        else
        {
            _logger.LogWarning("Handled client error ({Status}): {Message}", status, ex.Message);
        }

        var payload = new ApiErrorResponse(
            Status: status,
            Title: title,
            Message: message,
            TraceId: context.TraceIdentifier,
            TimestampUtc: DateTimeOffset.UtcNow,
            Detail: _env.IsDevelopment() ? ex.ToString() : null);

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }

    private static (int Status, string Title, string Message) MapException(Exception ex)
    {
        return ex switch
        {
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Không tìm thấy dữ liệu",
                string.IsNullOrWhiteSpace(ex.Message) ? "Tài nguyên yêu cầu không tồn tại." : ex.Message),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                string.IsNullOrWhiteSpace(ex.Message) ? "Bạn không có quyền truy cập." : ex.Message),

            ArgumentException or InvalidOperationException => (
                StatusCodes.Status400BadRequest,
                "Yêu cầu không hợp lệ",
                string.IsNullOrWhiteSpace(ex.Message) ? "Dữ liệu đầu vào không hợp lệ." : ex.Message),

            DbUpdateException dbEx => MapDbUpdateException(dbEx),

            NpgsqlException => (
                StatusCodes.Status503ServiceUnavailable,
                "Lỗi kết nối cơ sở dữ liệu",
                "Không thể kết nối hoặc truy vấn PostgreSQL. Vui lòng kiểm tra /health."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Lỗi hệ thống",
                "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.")
        };
    }

    private static (int Status, string Title, string Message) MapDbUpdateException(DbUpdateException ex)
    {
        if (ex.InnerException is PostgresException pgEx)
        {
            return pgEx.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => (
                    StatusCodes.Status409Conflict,
                    "Dữ liệu bị trùng",
                    "Bản ghi đã tồn tại (vi phạm ràng buộc duy nhất)."),
                PostgresErrorCodes.ForeignKeyViolation => (
                    StatusCodes.Status409Conflict,
                    "Vi phạm ràng buộc khóa ngoại",
                    "Không thể thực hiện vì dữ liệu liên quan không tồn tại hoặc đang được sử dụng."),
                PostgresErrorCodes.CheckViolation => (
                    StatusCodes.Status400BadRequest,
                    "Dữ liệu không hợp lệ",
                    "Giá trị không thỏa mãn ràng buộc kiểm tra của cơ sở dữ liệu."),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Lỗi cập nhật cơ sở dữ liệu",
                    "Không thể lưu thay đổi vào cơ sở dữ liệu.")
            };
        }

        return (
            StatusCodes.Status409Conflict,
            "Xung đột dữ liệu",
            "Không thể cập nhật dữ liệu do xung đột ràng buộc.");
    }
}
