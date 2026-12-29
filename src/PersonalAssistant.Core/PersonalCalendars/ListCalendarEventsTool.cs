using System.Text;
using System.Text.Json;
using PersonalAssistant.Core.Appointments;
using PersonalAssistant.Core.Assistant;
using PersonalAssistant.Core.MorningBriefs;
using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Core.PersonalCalendars;

internal sealed class ListCalendarEventsTool(
    IPersonalCalendarProvider calendars,
    UserProfile user,
    TimeProvider clock,
    TimeZoneInfo timeZone) : IAssistantTool
{
    public const int DefaultDays = 7;
    public const int MaxDays = 62;

    public string Name => "list_calendar_events";

    public string Description =>
        "Mostra os eventos do Apple Calendar da pessoa num período. " +
        "Use junto com list_appointments para perguntas sobre agenda, disponibilidade ou \"o que eu tenho amanhã\". " +
        $"Sem datas, mostra os próximos {DefaultDays} dias. O período pode ter no máximo {MaxDays} dias. " +
        "É só leitura: você não consegue criar, mudar nem apagar eventos no Apple Calendar. " +
        "Compromissos novos pedidos no chat ficam salvos só aqui no assistente, com add_appointment.";

    public string InputSchema => """
        {
          "type": "object",
          "properties": {
            "from_date": { "type": "string", "description": "Primeiro dia, no formato AAAA-MM-DD" },
            "to_date": { "type": "string", "description": "Último dia (incluído), no formato AAAA-MM-DD" }
          }
        }
        """;

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(AppointmentText.LocalNow(clock, timeZone));
        var fromText = AppointmentText.GetOptionalString(input, "from_date");
        var toText = AppointmentText.GetOptionalString(input, "to_date");
        var fromDate = fromText is null ? today : AppointmentText.ParseDate(fromText, "from_date");
        var toDate = toText is null ? fromDate.AddDays(DefaultDays - 1) : AppointmentText.ParseDate(toText, "to_date");

        if (toDate < fromDate)
        {
            throw new AssistantToolException("O campo to_date não pode ser antes de from_date.");
        }

        if (toDate.DayNumber - fromDate.DayNumber >= MaxDays)
        {
            throw new AssistantToolException($"O período pode ter no máximo {MaxDays} dias.");
        }

        var events = await calendars.GetEventsAsync(user, fromDate, toDate, cancellationToken);

        if (events is null)
        {
            return "O Apple Calendar não pôde ser lido agora. Diga isso à pessoa e sugira conferir no app.";
        }

        if (events.Count == 0)
        {
            return "Nenhum evento no Apple Calendar nesse período.";
        }

        var result = new StringBuilder($"Eventos do Apple Calendar {PersonalEventText.ExternalContentWarning}:");

        foreach (var calendarEvent in events)
        {
            result.Append(
                $"\n- {PortugueseDates.FormatShort(calendarEvent.Date)}, {PersonalEventText.Describe(calendarEvent)}");
        }

        return result.ToString();
    }
}
