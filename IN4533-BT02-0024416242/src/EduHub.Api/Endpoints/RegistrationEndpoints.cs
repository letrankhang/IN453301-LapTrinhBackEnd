using EduHub.Api.Models;
using Npgsql;

namespace EduHub.Api.Endpoints;

public static class RegistrationEndpoints
{
    private const string ProblemBase = "https://eduhub.example/problems/";

    public static void MapRegistrationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/courses/{courseId:int}/registrations", GetByCourse);
        app.MapPost("/api/v1/courses/{courseId:int}/registrations", Create);
        app.MapPatch("/api/v1/registrations/{id:int}", UpdateStatus);
    }

    // GET: danh sách phiếu đăng ký của một khoá học
    private static async Task<IResult> GetByCourse(int courseId, NpgsqlDataSource db, HttpContext http)
    {
        await using var conn = await db.OpenConnectionAsync();

        if (!await ExistsAsync(conn, "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @id)", courseId))
            return CourseNotFound(courseId, http);

        await using var cmd = new NpgsqlCommand(
            """
            SELECT id, member_id, course_id, status
            FROM registrations
            WHERE course_id = @courseId
            ORDER BY id
            """, conn);
        cmd.Parameters.AddWithValue("courseId", courseId);

        var list = new List<RegistrationDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add(ReadRegistration(reader));

        return Results.Ok(list);
    }

    // POST: tạo phiếu đăng ký mới (trạng thái mặc định pending)
    private static async Task<IResult> Create(
        int courseId, CreateRegistrationRequest body, NpgsqlDataSource db, HttpContext http)
    {
        if (body.MemberId is not int memberId || memberId <= 0)
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["memberId"] = ["memberId là bắt buộc và phải là số nguyên dương."] },
                instance: http.Request.Path);

        await using var conn = await db.OpenConnectionAsync();

        if (!await ExistsAsync(conn, "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @id)", courseId))
            return CourseNotFound(courseId, http);

        if (!await ExistsAsync(conn, "SELECT EXISTS (SELECT 1 FROM members WHERE id = @id)", memberId))
            return Results.Problem(
                type: ProblemBase + "member-not-found",
                title: "Không tìm thấy thành viên",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Không có thành viên với id {memberId}.",
                instance: http.Request.Path);

        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO registrations (member_id, course_id)
            VALUES (@memberId, @courseId)
            RETURNING id, member_id, course_id, status
            """, conn);
        cmd.Parameters.AddWithValue("memberId", memberId);
        cmd.Parameters.AddWithValue("courseId", courseId);

        try
        {
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            var created = ReadRegistration(reader);
            return Results.Created($"/api/v1/registrations/{created.Id}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Vi phạm UNIQUE (member_id, course_id): thành viên đã đăng ký khoá này
            return Results.Problem(
                type: ProblemBase + "duplicate-registration",
                title: "Thành viên đã đăng ký khoá học này",
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Thành viên {memberId} đã có phiếu đăng ký cho khoá học {courseId}.",
                instance: http.Request.Path);
        }
    }

    // PATCH: đổi trạng thái phiếu sang confirmed hoặc cancelled
    private static async Task<IResult> UpdateStatus(
        int id, UpdateStatusRequest body, NpgsqlDataSource db, HttpContext http)
    {
        if (body.Status is not ("confirmed" or "cancelled"))
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["status"] = ["status chỉ nhận 'confirmed' hoặc 'cancelled'."] },
                instance: http.Request.Path);

        await using var conn = await db.OpenConnectionAsync();

        // Chỉ cập nhật khi phiếu chưa bị huỷ; điều kiện nằm trong cùng câu UPDATE
        // để hai request đồng thời không vượt qua được kiểm tra.
        await using var cmd = new NpgsqlCommand(
            """
            UPDATE registrations
            SET status = @status
            WHERE id = @id AND status <> 'cancelled'
            RETURNING id, member_id, course_id, status
            """, conn);
        cmd.Parameters.AddWithValue("status", body.Status);
        cmd.Parameters.AddWithValue("id", id);

        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
                return Results.Ok(ReadRegistration(reader));
        }

        // Không có dòng nào được cập nhật: phiếu không tồn tại, hoặc đã bị huỷ
        if (!await ExistsAsync(conn, "SELECT EXISTS (SELECT 1 FROM registrations WHERE id = @id)", id))
            return Results.Problem(
                type: ProblemBase + "registration-not-found",
                title: "Không tìm thấy phiếu đăng ký",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Không có phiếu đăng ký với id {id}.",
                instance: http.Request.Path);

        return Results.Problem(
            type: ProblemBase + "registration-cancelled",
            title: "Phiếu đăng ký đã bị huỷ",
            statusCode: StatusCodes.Status409Conflict,
            detail: $"Phiếu {id} đã ở trạng thái cancelled nên không thể đổi trạng thái.",
            instance: http.Request.Path);
    }

    private static async Task<bool> ExistsAsync(NpgsqlConnection conn, string sql, int id)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    private static RegistrationDto ReadRegistration(NpgsqlDataReader r) =>
        new(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetString(3));

    private static IResult CourseNotFound(int courseId, HttpContext http) =>
        Results.Problem(
            type: ProblemBase + "course-not-found",
            title: "Không tìm thấy khoá học",
            statusCode: StatusCodes.Status404NotFound,
            detail: $"Không có khoá học với id {courseId}.",
            instance: http.Request.Path);
}
