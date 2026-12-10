using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using MimeKit;
using NUnit.Framework;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Common;

/// <summary>
/// Reads test e-mails over IMAP (Gmail by default). Subjects to look for can hold alternatives separated by
/// <c>|</c>. Only the newest 50 messages of the inbox are searched.
/// </summary>
public sealed class EmailServices(string host = "imap.gmail.com", int port = 993)
{
    private const int MessagesToSearch = 50;

    private static readonly LogHelper Logger = LogHelper.For<EmailServices>();

    /// <summary>The bodies of the messages whose subject contains the keyword.</summary>
    public List<string> GetEmailsBySubject(string username, string password, string keyword)
    {
        var contents = new List<string>();
        SearchInbox(username, password, keyword, FolderAccess.ReadOnly, (inbox, id, subject) =>
        {
            Logger.Info("Found '{Subject:l}'", subject);
            contents.Add(GetText(inbox.GetMessage(id)));
        });
        return contents;
    }

    /// <summary>Checks the inbox every second until a message arrives or the timeout ends; then returns what it has.</summary>
    public List<string> GetEmailsBySubject(string username, string password, string keyword, int timeoutSeconds)
    {
        DateTime end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        while (true)
        {
            List<string> emails = GetEmailsBySubject(username, password, keyword);
            if (emails.Count > 0 || DateTime.UtcNow >= end)
            {
                Logger.Info("{Count} e-mails titled '{Keyword:l}'", emails.Count, keyword);
                return emails;
            }
            CommonActions.HoldOn(Constants.Timeout1S);
        }
    }

    public bool IsEmailExist(string username, string password, string keyword) =>
        GetEmailsBySubject(username, password, keyword).Count > 0;

    public void DeleteEmailsBySubject(string username, string password, string subjectToDelete) =>
        SearchInbox(username, password, subjectToDelete, FolderAccess.ReadWrite, (inbox, id, subject) =>
        {
            inbox.AddFlags(id, MessageFlags.Deleted, silent: true);
            Logger.Info("Deleted '{Subject:l}'", subject);
        });

    /// <summary>The last link on the first line that has one, or null.</summary>
    public static string? GetUrlFromEmailContent(string content) =>
        content.Split('\n')
            .Select(line => Regex.Matches(line.Trim(), "https?://[^ ]*").LastOrDefault()?.Value)
            .FirstOrDefault(url => url != null);

    /// <summary>The target of every HTML link.</summary>
    public static List<string> GetListUrlFromEmailContent(string content) =>
        [.. Regex.Matches(content, "<[^>]+href=\"(.*?)\"[^>]*>").Select(match => match.Groups[1].Value)];

    /// <summary>The target of the last HTML link on a line that contains the button's title, or an empty string.</summary>
    public static string GetUrlOfButton(string content, string buttonTitle) =>
        content.Split('\n').Where(line => line.Contains(buttonTitle)).SelectMany(GetListUrlFromEmailContent).LastOrDefault() ?? "";

    /// <summary>The first number of exactly six digits.</summary>
    public static string GetSixDigitVerificationCode(string content) => GetVerificationCode(content, "\\b([0-9]{6})\\b");

    /// <summary>The number after the words <c>verification code:</c>.</summary>
    public static string GetLabeledVerificationCode(string content) =>
        GetVerificationCode(content, "verification code:\\s+([0-9]+)");

    private static string GetVerificationCode(string content, string pattern)
    {
        Match match = Regex.Match(content, pattern);
        return match.Success ? match.Groups[1].Value : throw new AssertionException("Verification code not found.");
    }

    private static string GetText(MimeMessage message) =>
        string.Join('\n', new[] { message.TextBody, message.HtmlBody }.Where(body => !string.IsNullOrEmpty(body)));

    /// <summary>The app password of the profile's own mailbox wins over the password given by the test.</summary>
    private static string ResolvePassword(string username, string password) =>
        ParameterHelper.Get("IMAP_EMAIL") == username ? ParameterHelper.Get("IMAP_PASSWORD", password) : password;

    private void SearchInbox(
        string username, string password, string keyword, FolderAccess access, Action<IMailFolder, UniqueId, string> onMatch)
    {
        string[] subjects = keyword.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        using var client = new ImapClient();
        client.Connect(host, port, SecureSocketOptions.SslOnConnect);
        client.Authenticate(username, ResolvePassword(username, password));
        IMailFolder inbox = client.Inbox!;
        inbox.Open(access);
        if (inbox.Count > 0)
        {
            int first = Math.Max(0, inbox.Count - MessagesToSearch);
            foreach (IMessageSummary message in inbox.Fetch(first, -1, MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope))
            {
                if (message.Envelope?.Subject is { } subject && subjects.Any(subject.Contains))
                {
                    onMatch(inbox, message.UniqueId, subject);
                }
            }
        }
        inbox.Close(expunge: access == FolderAccess.ReadWrite);
        client.Disconnect(quit: true);
    }
}
