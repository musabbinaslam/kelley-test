using LiveWire.Web.Models;

namespace LiveWire.Web.Services;

public enum SignalIngestOutcome
{
    Created,
    Duplicate,
    Invalid
}

public sealed class SignalIngestResult
{
    public SignalIngestOutcome Outcome { get; init; }
    public Signal? Signal { get; init; }
    public IDictionary<string, string[]>? Errors { get; init; }

    public static SignalIngestResult Created(Signal signal) =>
        new() { Outcome = SignalIngestOutcome.Created, Signal = signal };

    public static SignalIngestResult Duplicate() =>
        new() { Outcome = SignalIngestOutcome.Duplicate };

    public static SignalIngestResult Invalid(IDictionary<string, string[]> errors) =>
        new() { Outcome = SignalIngestOutcome.Invalid, Errors = errors };
}
