using PA.EDI.Utility;
using System.Globalization;

namespace PA.EDI.Model;

public abstract class EdiReader : IDisposable
{
    #region Reader State
    protected internal enum State
    {
        Start,

        Complete,

        Closed,

        SegmentStart,

        Segment,

        SegmentName,

        ElementStart,

        Element,

        ComponentStart,

        Component,

        PostValue,

        Error,

        Finished
    }
    #endregion

    // current Token data
    EdiToken _tokenType;
    internal State _currentState;
    private CultureInfo _culture;
    private readonly IEdiGrammar _grammar;
    private object _value;
    private EdiPosition _currentPosition;
    private readonly List<EdiPosition> _stack;
    private int? _maxDepth;
    private bool _hasExceededMaxDepth;
    private string _Path;

    public bool SuppressBadEscapeSequenceErrors { get; set; }

    public int SegmentCount {
        get {
            return (_stack?.Count > 0 ? _stack[0].Position : _currentPosition.Position) + 1;
        }
    }

    protected State CurrentState {
        get { return _currentState; }
    }

    public IEdiGrammar Grammar {
        get { return _grammar; }
    }

    public CultureInfo Culture {
        get { return _culture ?? CultureInfo.InvariantCulture; }
        set { _culture = value; }
    }

    public int? MaxDepth {
        get { return _maxDepth; }
        set {
            if (value <= 0)
                throw new ArgumentException("Value must be positive.", nameof(value));

            _maxDepth = value;
        }
    }

    public virtual EdiToken TokenType {
        get { return _tokenType; }
    }

    public virtual object Value {
        get { return _value; }
    }


    public virtual Type ValueType {
        get { return (_value != null) ? _value.GetType() : null; }
    }

    public virtual int Depth {
        get {
            int depth = _stack.Count;
            if (TokenType.IsStartToken() || _currentPosition.Type == EdiContainerType.None)
                return depth;
            else
                return depth + 1;
        }
    }

    public string Path {
        get {
            return _Path;
        }
    }

    #region EDI Logical Structure
    protected bool IsServiceStringAdvice {
        get {
            return Grammar.ServiceStringAdviceTag != null && 
                   TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.ServiceStringAdviceTag;
        }
    }
    public bool IsStartInterchange {
        get {
            return TokenType == EdiToken.SegmentName && 
                   _currentPosition.SegmentName == Grammar.InterchangeHeaderTag;
        }
    }

    public bool IsEndInterchange {
        get {
            return TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.InterchangeTrailerTag;
        }
    }

    public bool IsStartGroup {
        get {
            return TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.FunctionalGroupHeaderTag;
        }
    }

    public bool IsEndGroup {
        get {
            return TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.FunctionalGroupTrailerTag;
        }
    }

    public bool IsStartMessage {
        get {
            return TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.MessageHeaderTag;
        }
    }

    public bool IsEndMessage {
        get {
            return TokenType == EdiToken.SegmentName &&
                   _currentPosition.SegmentName == Grammar.MessageTrailerTag;
        }
    }
    #endregion 

    protected EdiReader(IEdiGrammar grammar) {
        if (null == grammar)
            throw new ArgumentNullException(nameof(grammar));
        _currentState = State.Start;
        _grammar = grammar;
        _stack = new List<EdiPosition>(4);
        _maxDepth = 5; // SEGMENT/ELEMENT/COMPONENT/VALUE
    }

    private string GetCurrentPath() {
        if (_currentPosition.Type == EdiContainerType.None)
            return string.Empty;

        bool startingSegment = _currentState != State.SegmentStart;

        IEnumerable<EdiPosition> positions = (!startingSegment)
            ? _stack
            : _stack.Concat([_currentPosition]);

        return EdiPosition.BuildPath(positions);
    }

    private void Push(EdiContainerType value) {
        if (_currentPosition.Type == EdiContainerType.None) {
            _currentPosition = new EdiPosition(value);
        } else {
            _stack.Add(_currentPosition);
            _currentPosition = new EdiPosition(value, _currentPosition);

            // this is a little hacky because Depth increases when first property/value is written but only testing here is faster/simpler
            if (_maxDepth != null && Depth + 1 > _maxDepth && !_hasExceededMaxDepth) {
                _hasExceededMaxDepth = true;
                throw EdiReaderException.Create(this, "The reader's MaxDepth of {0} has been exceeded.".FormatWith(CultureInfo.InvariantCulture, _maxDepth));
            }
        }
    }

    private EdiContainerType Pop() {
        EdiPosition oldPosition;
        if (_stack.Count > 0) {
            oldPosition = _currentPosition;
            _currentPosition = _stack[_stack.Count - 1];
            _stack.RemoveAt(_stack.Count - 1);
        } else {
            oldPosition = _currentPosition;
            _currentPosition = new EdiPosition();
        }
        if (_maxDepth != null && Depth <= _maxDepth)
            _hasExceededMaxDepth = false;

        return oldPosition.Type;
    }

    /// <summary>
    /// Skips the children of the current token.
    /// </summary>
    public void Skip() {
        if (TokenType == EdiToken.SegmentName)
            Read();

        if (TokenType.IsStartToken()) {
            int depth = Depth;

            while (Read() && (depth < Depth)) {
            }
        }
    }

    private EdiContainerType Peek() => _currentPosition.Type;

    public abstract bool Read();

    public abstract int? ReadAsInt32();

    public abstract long? ReadAsInt64();

    public abstract string ReadAsString();

    public abstract decimal? ReadAsDecimal(Picture? picture);

    public abstract DateTime? ReadAsDateTime();

    #region Read Internal Methods

    internal virtual bool ReadInternal() => throw new NotImplementedException();

    internal decimal? ReadAsDecimalInternal(Picture? picture) {
        EdiToken t;
        if (!ReadInternal()) {
            SetToken(EdiToken.None);
            return null;
        }

        t = TokenType;
        if (t == EdiToken.Null)
            return null;
        if (t == EdiToken.String) {
            string s = (string)Value;
            if (s != null) {
                s = s.TrimStart('Z'); // Z suppresses leading zeros
            }
            if (string.IsNullOrEmpty(s)) {
                SetToken(EdiToken.Null);
                return null;
            }
            decimal d;
            if (s.TryParse(picture, Grammar.DecimalMark, out d)) {
                SetToken(EdiToken.Float, d, false);
                return d;
            }
            throw EdiReaderException.Create(this, "Could not convert string to decimal: {0}.".FormatWith(CultureInfo.InvariantCulture, Value));
        }
        throw EdiReaderException.Create(this, "Error reading decimal. Unexpected token: {0}.".FormatWith(CultureInfo.InvariantCulture, t));
    }

    internal int? ReadAsInt32Internal() {
        EdiToken t;
        if (!ReadInternal()) {
            SetToken(EdiToken.None);
            return null;
        } else {
            t = TokenType;
        }
        if (t == EdiToken.Null)
            return null;
        int i;
        if (t == EdiToken.String) {
            string s = (string)Value;
            if (s != null) {
                s = s.TrimStart('Z'); // Z suppresses leading zeros
            }
            if (string.IsNullOrEmpty(s)) {
                SetToken(EdiToken.Null);
                return null;
            }
            if (int.TryParse(s, NumberStyles.Integer, Culture, out i)) {
                SetToken(EdiToken.Integer, i, false);
                return i;
            }
            throw EdiReaderException.Create(this, "Could not convert string to integer: {0}.".FormatWith(CultureInfo.InvariantCulture, Value));
        }
        throw EdiReaderException.Create(this, "Error reading integer. Unexpected token: {0}.".FormatWith(CultureInfo.InvariantCulture, TokenType));
    }

    internal long? ReadAsInt64Internal() {
        EdiToken t;
        if (!ReadInternal()) {
            SetToken(EdiToken.None);
            return null;
        } else {
            t = TokenType;
        }
        if (t == EdiToken.Null)
            return null;
        long i;
        if (t == EdiToken.String) {
            string s = (string)Value;
            if (s != null) {
                s = s.TrimStart('Z'); // Z suppresses leading zeros
            }
            if (string.IsNullOrEmpty(s)) {
                SetToken(EdiToken.Null);
                return null;
            }
            if (long.TryParse(s, NumberStyles.Integer, Culture, out i)) {
                SetToken(EdiToken.Integer, i, false);
                return i;
            }
            throw EdiReaderException.Create(this, "Could not convert string to Int64: {0}.".FormatWith(CultureInfo.InvariantCulture, Value));
        }
        throw EdiReaderException.Create(this, "Error reading Int64. Unexpected token: {0}.".FormatWith(CultureInfo.InvariantCulture, TokenType));
    }

    internal string ReadAsStringInternal() {
        EdiToken t;
        if (!ReadInternal()) {
            SetToken(EdiToken.None);
            return null;
        } else {
            t = TokenType;
        }
        if (t == EdiToken.String)
            return (string)Value;

        if (t == EdiToken.Null)
            return null;

        if (t.IsPrimitiveToken()) {
            if (Value != null) {
                string s;
                if (Value is IFormattable)
                    s = ((IFormattable)Value).ToString(null, Culture);
                else
                    s = Value.ToString();

                SetToken(EdiToken.String, s, false);
                return s;
            }
        }
        throw EdiReaderException.Create(this, "Error reading string. Unexpected token: {0}.".FormatWith(CultureInfo.InvariantCulture, t));
    }

    internal DateTime? ReadAsDateTimeInternal() {
        if (!ReadInternal()) {
            SetToken(EdiToken.None);
            return null;
        }
        if (TokenType == EdiToken.Date)
            return (DateTime)Value;

        if (TokenType == EdiToken.Null)
            return null;

        if (TokenType == EdiToken.String) {
            string s = (string)Value;
            if (string.IsNullOrEmpty(s)) {
                SetToken(EdiToken.Null);
                return null;
            }
            DateTime dt;
            
            if (DateTime.TryParse(s, Culture, DateTimeStyles.RoundtripKind, out dt)) {
                SetToken(EdiToken.Date, dt, false);
                return dt;
            }
            throw EdiReaderException.Create(this, "Could not convert string to DateTime: {0}.".FormatWith(CultureInfo.InvariantCulture, Value));
        }
        
        throw EdiReaderException.Create(this, "Error reading date. Unexpected token: {0}.".FormatWith(CultureInfo.InvariantCulture, TokenType));
    } 
    #endregion

    internal EdiPosition GetPosition(int depth) {
        if (depth < _stack.Count)
            return _stack[depth];

        return _currentPosition;
    }

    #region Set Token
    /// <summary>
    /// Sets the current token.
    /// </summary>
    /// <param name="newToken">The new token.</param>
    protected void SetToken(EdiToken newToken) => SetToken(newToken, null, true);

    /// <summary>
    /// Sets the current token and value.
    /// </summary>
    /// <param name="newToken">The new token.</param>
    /// <param name="value">The value.</param>
    protected void SetToken(EdiToken newToken, object value) => SetToken(newToken, value, true);

    internal void SetToken(EdiToken newToken, object value, bool updateIndex) {
        _tokenType = newToken;
        _value = value;

        switch (newToken) {
            case EdiToken.SegmentStart:
                while (Peek() > EdiContainerType.Segment) {
                    Pop();
                }
                if (Peek() == EdiContainerType.None) {
                    Push(EdiContainerType.Segment);
                }
                if (updateIndex) {
                    IncrementPosition();
                }
                _currentState = State.SegmentStart;
                break;
            case EdiToken.ElementStart:
                while (Peek() > EdiContainerType.Element) {
                    Pop();
                }
                if (Peek() == EdiContainerType.Segment) {
                    Push(EdiContainerType.Element);
                }
                if (updateIndex) {
                    IncrementPosition();
                }
                _currentState = State.ElementStart;
                break;
            case EdiToken.ComponentStart:
                while (Peek() > EdiContainerType.Component) {
                    Pop();
                }
                if (Peek() == EdiContainerType.Element) {
                    Push(EdiContainerType.Component);
                }
                if (updateIndex) {
                    IncrementPosition();
                }
                _currentState = State.ComponentStart;

                break;
            case EdiToken.SegmentName:
                _currentState = State.SegmentName;
                _currentPosition.SegmentName = (string)value;
                break;
            case EdiToken.String:
            case EdiToken.Integer:
            case EdiToken.Float:
            case EdiToken.Boolean:
            case EdiToken.Date:
            case EdiToken.Null:
                SetPostValueState();
                break;
        }
        if (newToken.IsStartToken()) { 
            _Path = GetCurrentPath();
        }
    } 
    #endregion

    internal void SetPostValueState() {
        if (Peek() != EdiContainerType.None)
            _currentState = State.PostValue;
        else
            SetFinished();
    }

    private void IncrementPosition() {
        if (_currentPosition.HasIndex) { 
            _currentPosition.Position++;
        }
    }


    private void SetFinished() => _currentState = State.Finished;

    public virtual void Close() {
        _currentState = State.Closed;
        _tokenType = EdiToken.None;
        _value = null;
    }

    #region IDisposable
    void IDisposable.Dispose() => Dispose(true);

    protected virtual void Dispose(bool disposing) {
        if (_currentState != State.Closed && disposing)
            Close();
    }


    #endregion

}
