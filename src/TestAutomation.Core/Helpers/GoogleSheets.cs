using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

namespace TestAutomation.Core.Helpers;

/// <summary>Reads and writes Google Sheets with the service account in <c>Resources/data</c>.</summary>
public static class GoogleSheets
{
    /// <summary>The cells of a range; short rows are filled up with empty strings.</summary>
    public static List<List<object>> Read(string spreadsheetId, string range)
    {
        using SheetsService service = CreateService();
        IList<IList<object>> rows = service.Spreadsheets.Values.Get(spreadsheetId, range).Execute().Values ?? [];
        int width = rows.Count == 0 ? 0 : rows.Max(row => row.Count);
        return [.. rows.Select(row => row.Concat(Enumerable.Repeat<object>("", width - row.Count)).ToList())];
    }

    public static void Write(string spreadsheetId, string range, IList<IList<object>> values)
    {
        using SheetsService service = CreateService();
        var request = service.Spreadsheets.Values.Update(new ValueRange { Values = values }, spreadsheetId, range);
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        request.Execute();
    }

    private static SheetsService CreateService()
    {
        GoogleCredential credential = CredentialFactory
            .FromFile<ServiceAccountCredential>(Constants.GoogleSheetCredentialsPath)
            .ToGoogleCredential()
            .CreateScoped(SheetsService.Scope.Spreadsheets);
        return new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "Test automation",
        });
    }
}
