using Microsoft.Data.SqlClient;
using System.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
var app = builder.Build();
app.MapGet("/", () => Results.Json(new { service = "Tax Office Notes API", endpoint = "/api/notes" }));
app.MapGet("/api/notes", async (IConfiguration configuration) =>
{
    try
    {
        var connectionString = configuration.GetConnectionString("TaxOfficeDB")
            ?? throw new InvalidOperationException("Connection string TaxOfficeDB is missing.");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT NoteId, Login, Title, NoteText, CreatedAt, DueDate, TitleWithLogin, DueDateFormatted FROM dbo.vw_NotesApi ORDER BY NoteId", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var notes = new List<NoteDto>();
        while (await reader.ReadAsync())
        {
            notes.Add(new NoteDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetDateTime(4), reader.GetDateTime(5), reader.GetString(6), reader.GetString(7)));
        }
        return Results.Ok(notes);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Database request failed", detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
    }
});
app.Run();

record NoteDto(int NoteId, string Login, string Title, string NoteText, DateTime CreatedAt, DateTime DueDate, string TitleWithLogin, string DueDateFormatted);
