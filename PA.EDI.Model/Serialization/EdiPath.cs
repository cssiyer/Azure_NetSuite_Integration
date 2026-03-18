using System.Text.RegularExpressions;

namespace PA.EDI.Model;

public struct EdiPath : IComparable<EdiPath>, IEquatable<EdiPath>
{

    private const string PARSE_PATTERN = @"^([A-Z]{1}[A-Z0-9]{1,3}|\*)?([\[\/]{1}([\d\.\*]+)\]?)?([\[\/]{1}(\d+?|\*)\]?)?$"; // supports both "STX/2/1 and STX[2][1]"
                                         
    private readonly EdiPathFragment _SegmentPart;
    private readonly EdiPathFragment _ElementPart;
    private readonly EdiPathFragment _ComponentPart;

    public EdiPathFragment Segment {
        get { return _SegmentPart; }
    }

    public EdiPathFragment Element {
        get { return _ElementPart; }
    }

    public EdiPathFragment Component {
        get { return _ComponentPart; }
    }

    public int ElementIndex {
        get { return _ElementPart.Index; }
    }

    public int ComponentIndex {
        get { return _ComponentPart.Index; }
    }

    public EdiPath(EdiPathFragment segment) : this (segment, (EdiPathFragment)0, (EdiPathFragment)0) {
        
    }

    public EdiPath(EdiPathFragment segment, EdiPathFragment element) : this(segment, element, (EdiPathFragment)0) {
        
    }

    public EdiPath(EdiPathFragment segment, EdiPathFragment element, EdiPathFragment component) {
        _SegmentPart = segment;
        _ElementPart = element;
        _ComponentPart = component;
    }

    public override int GetHashCode() => _SegmentPart.GetHashCode() ^ _ElementPart.GetHashCode() ^ _ComponentPart.GetHashCode();

    public bool Equals(EdiPath other) => Segment.Equals(other.Segment) && Element.Equals(other.Element) && Component.Equals(other.Component);

    public override bool Equals(object obj) {
        if (obj != null && (obj is EdiPath || obj is string)) {
            var other = default(EdiPath);
            if (obj is EdiPath)
                other = (EdiPath)obj;
            else
                other = (EdiPath)(string)obj;
            return Equals(other);
        }
        return base.Equals(obj);
    }

    public override string ToString() => ToString("C", null);

    public string ToString(string format) => ToString(format, null);

    public string ToString(IFormatProvider formatProvider) => ToString("C", formatProvider);

    public string ToString(string format, IFormatProvider formatProvider) {
        var formatter = new EdiPathFormat();
        return formatter.Format(format, this, formatProvider);
    }

    public static EdiPath Parse(string text) {
        var match = Regex.Match(text, PARSE_PATTERN);
        if (match != null) {
            var segment = new EdiPathFragment(match.Groups[1].Value);
            var element = new EdiPathFragment(match.Groups[3].Value);
            var component = new EdiPathFragment(match.Groups[5].Value);
            return new EdiPath(segment, element, component);
        } else {
            return new EdiPath();
        }
    }

    public int CompareTo(EdiPath other) {
        var result = Segment.CompareTo(other.Segment);
        if (result == 0) result = Element.CompareTo(other.Element);
        if (result == 0) result = Component.CompareTo(other.Component);
        return result;
    }

    public static implicit operator string (EdiPath value) {
        return value.ToString();
    }

    public static explicit operator EdiPath(string value) {
        return Parse(value);
    }
}
