using System.Text.RegularExpressions;

namespace PA.EDI.Utility;

public enum PictureKind
{
    Alphanumeric,
    Numeric
}

public struct Picture
{
    private const string PARSE_PATTERN = @"([9X]{1})\s?\((\d+?)\)\s?(V9\((\d+?)\))?";
    private readonly byte _Precision;
    private readonly ushort _Scale;
    private readonly PictureKind _Kind;

    public int Scale {
        get { return _Scale; }
    }

    public int Precision {
        get { return _Precision; }
    }

    public PictureKind Kind {
        get { return _Kind; }
    }

    public bool HasPrecision {
        get {
            return _Precision > 0;
        }
    }

    public bool IsValid {
        get {
            return _Scale > 0;
        }
    }

    public Picture(ushort length) {
        _Scale = length;
        _Precision = 0;
        _Kind = PictureKind.Alphanumeric;
    }

    public Picture(ushort length, PictureKind kind) {
        _Scale = length;
        _Precision = 0;
        _Kind = kind;
    }

    public Picture(ushort integerLength, byte decimalLength) {
        _Scale = (ushort)(integerLength + decimalLength);
        _Precision = decimalLength;
        _Kind = PictureKind.Numeric;
    }

    public Picture(ushort integerLength, byte decimalLength, PictureKind kind) {
        _Scale = (ushort)(integerLength + decimalLength);
        _Precision = decimalLength;
        _Kind = kind;
    }

    public override int GetHashCode() => _Kind.GetHashCode() ^ _Scale.GetHashCode() ^ _Precision.GetHashCode();

    public override bool Equals(object obj) {
        if (obj != null && obj is Picture) {
            var other = ((Picture)obj);
            return other.Precision == Precision && other.Scale == Scale;
        }
        return base.Equals(obj);
    }

    public override string ToString() {
        switch (Kind) {
            case PictureKind.Alphanumeric:
                return string.Format("X({0})", Scale);
            case PictureKind.Numeric:
                return HasPrecision ? string.Format("9({0}) V9({1})", Scale - Precision, Precision) : string.Format("9({0})", Scale);
            default:
                return string.Format("{0}({1},{2})", Kind, Scale, Precision);
        }
    }

    public static Picture Parse(string text) {
        var match = Regex.Match(text, PARSE_PATTERN);

        if (match != null) {
            var kind = match.Groups[1].Value == "X" ? PictureKind.Alphanumeric : PictureKind.Numeric;
            var length = ushort.Parse(match.Groups[2].Value);
            byte decimalLength = 0;
            if (kind == PictureKind.Numeric && !string.IsNullOrWhiteSpace(match.Groups[3].Value)) {
                decimalLength = byte.Parse(match.Groups[4].Value);
            }
            return new Picture(length, decimalLength, kind);
        } else {
            return new Picture();
        }
    }

    public static implicit operator string(Picture value) {
        return value.ToString();
    }

    public static explicit operator Picture(string value) {
        return Parse(value);
    }
}
