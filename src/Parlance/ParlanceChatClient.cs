using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.AI;

namespace Parlance;

/// <summary>Options for <see cref="ParlanceChatClient"/>.</summary>
public sealed class ParlanceChatClientOptions
{
    /// <summary>Creates options for a culture.</summary>
    public ParlanceChatClientOptions(ParlanceOptions analysis) => Analysis = analysis ?? throw new ArgumentNullException(nameof(analysis));

    /// <summary>What to check.</summary>
    public ParlanceOptions Analysis { get; }

    /// <summary>Apply safe fixes (number, percent, currency, date formats, diacritics, month names) to non-streaming responses.</summary>
    public bool AutoFix { get; set; }

    /// <summary>Throw <see cref="ParlanceViolationException"/> when a finding at or above this severity remains. Null never throws.</summary>
    public Severity? ThrowAt { get; set; }

    /// <summary>Called with every report, for logging or metrics.</summary>
    public Action<ParlanceReport>? OnReport { get; set; }
}

/// <summary>Thrown when a response breaks the locale rules and <see cref="ParlanceChatClientOptions.ThrowAt"/> is set.</summary>
public sealed class ParlanceViolationException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ParlanceViolationException(ParlanceReport report)
        : base($"Response does not fit {report.Culture.Name}:{Environment.NewLine}{report}") => Report = report;

    /// <summary>The report that caused the exception.</summary>
    public ParlanceReport Report { get; }
}

/// <summary>
/// Middleware that checks every assistant response against a locale. The report is attached to
/// <see cref="ChatResponse.AdditionalProperties"/> under <see cref="ReportKey"/>.
/// </summary>
public sealed class ParlanceChatClient : DelegatingChatClient
{
    /// <summary>Key of the report in <see cref="ChatResponse.AdditionalProperties"/>.</summary>
    public const string ReportKey = "parlance.report";

    private readonly ParlanceChatClientOptions _options;

    /// <summary>Wraps <paramref name="innerClient"/>.</summary>
    public ParlanceChatClient(IChatClient innerClient, ParlanceChatClientOptions options)
        : base(innerClient) => _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);

        var contents = response.Messages
            .Where(m => m.Role == ChatRole.Assistant)
            .SelectMany(m => m.Contents.OfType<TextContent>())
            .ToList();

        var segments = contents.Select((c, i) => ((string?)i.ToString(System.Globalization.CultureInfo.InvariantCulture), c.Text ?? string.Empty)).ToList();
        var report = ParlanceAnalyzer.Analyze(segments, _options.Analysis);

        if (_options.AutoFix && !report.IsClean)
        {
            for (var i = 0; i < contents.Count; i++)
            {
                contents[i].Text = ParlanceFixer.Apply(contents[i].Text ?? string.Empty, report.Findings, i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            var fixedSegments = contents.Select((c, i) => ((string?)i.ToString(System.Globalization.CultureInfo.InvariantCulture), c.Text ?? string.Empty));
            report = ParlanceAnalyzer.Analyze(fixedSegments, _options.Analysis);
        }

        Publish(report);
        (response.AdditionalProperties ??= new AdditionalPropertiesDictionary())[ReportKey] = report;
        return response;
    }

    /// <summary>
    /// Streams updates unchanged and checks the full text when the stream ends. Streaming text cannot be fixed after
    /// it was sent, so <see cref="ParlanceChatClientOptions.AutoFix"/> does not apply here; <see cref="ParlanceChatClientOptions.ThrowAt"/> throws at the end of the stream.
    /// </summary>
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var text = new StringBuilder();
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken).ConfigureAwait(false))
        {
            if (update.Role is null || update.Role == ChatRole.Assistant)
            {
                text.Append(update.Text);
            }

            yield return update;
        }

        Publish(ParlanceAnalyzer.Analyze(text.ToString(), _options.Analysis));
    }

    private void Publish(ParlanceReport report)
    {
        _options.OnReport?.Invoke(report);
        if (_options.ThrowAt is { } min && report.HasAtLeast(min))
        {
            throw new ParlanceViolationException(report);
        }
    }
}

/// <summary>Registration helpers.</summary>
public static class ParlanceChatClientBuilderExtensions
{
    /// <summary>Adds <see cref="ParlanceChatClient"/> to the pipeline.</summary>
    /// <example><code>
    /// var client = new ChatClientBuilder(inner)
    ///     .UseParlance("de-DE", Formality.Formal, o => o.AutoFix = true)
    ///     .Build();
    /// </code></example>
    public static ChatClientBuilder UseParlance(
        this ChatClientBuilder builder,
        string culture,
        Formality formality = Formality.Auto,
        Action<ParlanceChatClientOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var options = new ParlanceChatClientOptions(new ParlanceOptions(culture) { Formality = formality });
        configure?.Invoke(options);
        return builder.Use(inner => new ParlanceChatClient(inner, options));
    }
}
