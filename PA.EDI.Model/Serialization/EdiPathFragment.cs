using System.Text.RegularExpressions;

namespace PA.EDI.Model;

public struct EdiPathFragment : IComparable, IEquatable<EdiPathFragment>
{
    private static Regex _RangePattern = new Regex(@"^(\d+|\*)\.\.(\d+|\*)$");
    private readonly string _Value;

    public EdiPathFragment(string fragment) {
        _Value = fragment;
    }

    public string Value {
        get {
            return _Value;
        }
    }

    public int Index {
        get {
            if (string.IsNullOrEmpty(Value))
                return 0;
            var index = 0;
            if (int.TryParse(Value, out index)) {
                return index;
            }
            throw new InvalidCastException(string.Format("Cannot convert the fragment value \"{0}\" to an Index. Must be a positive integer", Value));
        }
    }

    public int Min {
        get {
            if (!IsRange) return HasIndex ? Index : 0;
            if ("*..*".Equals(Value))
                throw new InvalidCastException(string.Format("Cannot convert the fragment value \"{0}\" to range. Use * instead", Value));
            var min = _RangePattern.Match(Value).Groups[1].Value;
            if ("*".Equals(min)) {
                return 0;
            }
            var index = 0;
            if (int.TryParse(min, out index)) {
                return index;
            }
            throw new InvalidCastException(string.Format("Cannot convert the fragment value \"{0}\" to range. Minimum must be the * or a positive integer", Value));
        }
    }

    public int Max {
        get {
            if (!IsRange) return HasIndex ? Index : 0; 
            if ("*..*".Equals(Value))
                throw new InvalidCastException(string.Format("Cannot convert the fragment value \"{0}\" to range. Use * instead", Value));
            var max = _RangePattern.Match(Value).Groups[2].Value;
            if ("*".Equals(max)) {
                return int.MaxValue;
            }
            var index = 0;
            if (int.TryParse(max, out index)) {
                return index;
            }
            throw new InvalidCastException(string.Format("Cannot convert the fragment value \"{0}\" to range. Maximum must be the * or a positive integer", Value));
        }
    }

    public bool IsWildcard {
        get {
            return "*".Equals(Value);
        }
    }

    public bool IsRange {
        get {
            return Value?.Contains("..") == true;
        }
    }

    public bool HasValue {
        get {
            return !string.IsNullOrWhiteSpace(Value);
        }
    }

    public bool HasIndex {
        get {
            return !HasValue || (!IsWildcard && Regex.IsMatch(Value, @"^\d+$"));
        }
    }

    public override int GetHashCode() => (Value ?? "0").GetHashCode();

    public override bool Equals(object obj) {
        if (obj != null) {
            if (obj is EdiPathFragment) {
                return Equals((EdiPathFragment)obj);
            } else if (obj is int) {
                return Equals((EdiPathFragment)(int)obj);
            } else if (obj is string) {
                return Equals((EdiPathFragment)(string)obj);
            }
        }
        return base.Equals(obj);
    }

    public bool Equals(EdiPathFragment other) {
        bool eq = IsWildcard || other.IsWildcard || (HasIndex && other.HasIndex && Index.Equals(other.Index)) || Value.Equals(other.Value);

        if (!eq && (IsRange || other.HasIndex)) {
            return Min <= other.Index && Max >= other.Index;
        }
        else if (!eq && (HasIndex || other.IsRange)) {
            return other.Min <= Index && other.Max >= Index;
        }
        return eq;
    }

    public int CompareTo(object obj) {
        if (obj != null) {
            var other = default(EdiPathFragment);
            if (obj is EdiPathFragment) {
                other = (EdiPathFragment)obj;
            } else if (obj is int) {
                other = (EdiPathFragment)(int)obj;
            } else if (obj is string) {
                other = (EdiPathFragment)(string)obj;
            }
            if (Equals(other)) {
                return 0;
            } else if (other.HasIndex && HasIndex) {
                return Index.CompareTo(other.Index);
            } else if (other.HasIndex && IsRange) {
                return Max < other.Index ? -1 :
                       Min > other.Index ? 1 :
                       0;
            } else if (other.IsRange && HasIndex) {
                return Index < other.Min ? -1 :
                       Index > other.Max ? 1 :
                       0;
            } else {
                return string.Compare(Value, other.Value, StringComparison.OrdinalIgnoreCase);
            }
        }
        return 0;
    }

    public override string ToString() => Value;

public static implicit operator string(EdiPathFragment value) {
    return value.ToString();
}


public static explicit operator EdiPathFragment(string value) {
    return new EdiPathFragment(value);
}


public static explicit operator EdiPathFragment(int value) {
    return new EdiPathFragment(value.ToString());
}

public static explicit operator int(EdiPathFragment value) {
    return value.Index;
}
}
