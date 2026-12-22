namespace Exporter.Core;

/// <summary>
/// A bar is closed once a later bar has opened. The newest bar stays forming.
/// </summary>
public sealed class CloseTracker
{
    private DateTime? _formingOpenUtc;

    public DateTime? Observe(DateTime latestBarOpenUtc)
    {
        latestBarOpenUtc = DateTime.SpecifyKind(latestBarOpenUtc, DateTimeKind.Utc);
        if (_formingOpenUtc is null)
        {
            _formingOpenUtc = latestBarOpenUtc;
            return null;
        }

        if (latestBarOpenUtc <= _formingOpenUtc.Value)
            return null;

        DateTime closed = _formingOpenUtc.Value;
        _formingOpenUtc = latestBarOpenUtc;
        return closed;
    }
}
