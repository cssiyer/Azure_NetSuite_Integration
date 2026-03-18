namespace PA.EDI.Model;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
public sealed class EdiSegmentGroupAttribute : EdiStructureAttribute
{
    private EdiPath[] _Members = new EdiPath[1];
    private EdiPath? _EndPath;

    public EdiSegmentGroupAttribute(string segmentStart, params string[] includedSegments) {
        _Members = new[] { segmentStart }.Concat(includedSegments).Select(x => (EdiPath)x).ToArray();
    }
    
    internal EdiPath StartInternal {
        get { return _Members[0]; }
    }

    internal EdiPath? SequenceEndInternal {
        get { return _EndPath; }
    }
    internal EdiPath[] Members {
        get { return _Members; }
    }

    public string Start {
        get { return _Members[0]; }
        set { _Members[0] = (EdiPath)value; }
    }
    
    public string SequenceEnd {
        get { return _EndPath.HasValue ? (string)_EndPath.Value : null; }
        set { _EndPath = value != null ? new EdiPath?((EdiPath)value) : null; }
    }

    public bool Contains(string segmentName) {
        if (_Members.Length == 1) {
            throw new InvalidOperationException("Cannot determine if a segment name is contained in the segment group since the group members are not populated");
        }
        return _Members.Any(x => x.Segment.Equals(segmentName));
    }

    public override string ToString() {
        string text = string.Join(", ", _Members.Select(x => x.Segment));
        if (_EndPath.HasValue) {
            text += $" ↵ {_EndPath.Value.Segment}";
        }
        return text;
    }
}
