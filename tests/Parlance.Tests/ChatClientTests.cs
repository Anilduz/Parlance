using Microsoft.Extensions.AI;
using Xunit;

namespace Parlance.Tests;

public class ChatClientTests
{
    private sealed class FixedClient(string answer) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (var word in answer.Split(' '))
            {
                await Task.Yield();
                yield return new ChatResponseUpdate(ChatRole.Assistant, word + " ");
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }

    [Fact]
    public async Task Middleware_attaches_report_and_fixes()
    {
        ParlanceReport? seen = null;
        var client = new ChatClientBuilder(new FixedClient("Ihre Rechnung über 1,234.56 Euro ist am 12/25/2026 fällig."))
            .UseParlance("de-DE", Formality.Formal, o => { o.AutoFix = true; o.OnReport = r => seen = r; })
            .Build();

        var response = await client.GetResponseAsync("Wann ist die Rechnung fällig?");

        Assert.Equal("Ihre Rechnung über 1.234,56 Euro ist am 25.12.2026 fällig.", response.Text);
        Assert.NotNull(seen);
        Assert.True(seen!.IsClean);
        Assert.Same(seen, response.AdditionalProperties![ParlanceChatClient.ReportKey]);
    }

    [Fact]
    public async Task Middleware_throws_on_wrong_formality()
    {
        var client = new ChatClientBuilder(new FixedClient("Klar, du kannst das gerne machen."))
            .UseParlance("de-DE", Formality.Formal, o => o.ThrowAt = Severity.Error)
            .Build();

        var ex = await Assert.ThrowsAsync<ParlanceViolationException>(() => client.GetResponseAsync("Darf ich?"));
        Assert.Contains(ex.Report.Findings, f => f.RuleId == RuleIds.UnexpectedFormality);
    }

    [Fact]
    public async Task Streaming_reports_at_the_end()
    {
        ParlanceReport? seen = null;
        var client = new ChatClientBuilder(new FixedClient("Merci pour votre patience, tu recevras un e-mail."))
            .UseParlance("fr-FR", configure: o => o.OnReport = r => seen = r)
            .Build();

        var text = "";
        await foreach (var update in client.GetStreamingResponseAsync("Statut ?"))
        {
            text += update.Text;
        }

        Assert.StartsWith("Merci", text);
        Assert.NotNull(seen);
        Assert.Contains(seen!.Findings, f => f.RuleId == RuleIds.MixedFormality);
    }
}
