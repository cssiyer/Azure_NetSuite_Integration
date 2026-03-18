using PA.EDI.Utility;
using System.Globalization;
using System.Numerics;

namespace PA.EDI.Model;

public class EdiTextWriter : EdiWriter
{
    private readonly TextWriter _writer;
    private readonly bool[] _charEscapeFlags;
    private char[] _writeBuffer;
    private IArrayPool<char> _arrayPool;
    private bool _closing;

    public IArrayPool<char> ArrayPool {
        get { return _arrayPool; }
        set {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            _arrayPool = value;
        }
    }

    public override bool EscapeDecimalMarkInText {
        get {
            return Grammar.DecimalMark.HasValue && _charEscapeFlags[Grammar.DecimalMark.Value];
        }
        set {
            if (Grammar.DecimalMark.HasValue) {
                _charEscapeFlags[Grammar.DecimalMark.Value] = value;
            }
        }
    }

    public EdiTextWriter(TextWriter textWriter, IEdiGrammar grammar)
        : base(grammar) {
        if (textWriter == null) {
            throw new ArgumentNullException(nameof(textWriter));
        }

        _writer = textWriter;
        _charEscapeFlags = new bool[128];
        if (Grammar.ReleaseCharacter.HasValue) { 
            _charEscapeFlags[Grammar.DataElementSeparator] =
            _charEscapeFlags[Grammar.ComponentDataElementSeparator] =
            _charEscapeFlags[Grammar.SegmentNameDelimiter] =
            _charEscapeFlags[Grammar.SegmentTerminator] =
            _charEscapeFlags[Grammar.ReleaseCharacter.Value] = true;
        }
    }

    public override void Flush() => _writer.Flush();

    public override void Close() {
        _closing = true;
        base.Close();

        if (_writeBuffer != null) {
            BufferUtils.ReturnBuffer(_arrayPool, _writeBuffer);
            _writeBuffer = null;
        }

        if (CloseOutput && _writer != null) {
            _writer.Close();
        }
    }

    public override void WriteSegmentName(string name) {
        InternalWriteStart(EdiToken.SegmentName, EdiContainerType.Segment);
        InternalWriteSegmentName(name);
        _writer.Write(name);
        WriteSegmentNameDelimiter();
    }

    public override void WriteSegmentTerminator() {
         _writer.Write(Grammar.SegmentTerminator); 
        if (Formatting == Formatting.LinePerSegment) {
            WriteNewLine();
        }
    }

    protected override void WriteComponentDelimiter() => _writer.Write(Grammar.ComponentDataElementSeparator);

    protected override void WriteElementDelimiter() => _writer.Write(Grammar.DataElementSeparator);

    protected override void WriteSegmentNameDelimiter() => _writer.Write(Grammar.SegmentNameDelimiter);

    protected override void WriteNewLine() {
        switch (Grammar.SegmentTerminator) {
            case StringUtils.CarriageReturn:
                _writer.Write(StringUtils.LineFeed);
                break;
            case StringUtils.LineFeed:
                break;
            default:
                _writer.WriteLine();
                break;
        }
    }

    #region WriteValue methods

    public override void WriteValue(object value) {
        if (value is BigInteger) {
            InternalWriteValue(EdiToken.Integer);

            _writer.Write(((BigInteger)value).ToString(CultureInfo.InvariantCulture));
        } else
        {
            base.WriteValue(value);
        }
    }

    public override void WriteRaw(string fragment) => _writer.Write(fragment);

    public override void WriteValue(string value, Picture? picture) {
        InternalWriteValue(EdiToken.String);
        WriteEscapedString(value, picture);
    }

    private void WriteEscapedString(string value, Picture? picture) {
        EnsureWriteBuffer();
        var bufferPool = _arrayPool;

        if (value != null) {
            int lastWritePosition = 0;
            int valueLength = value.Length;

            if (StrictAlphanumericCharLimit) {
                var validPicture = picture != null && picture.Value.Kind == PictureKind.Alphanumeric && picture.Value.IsValid;
                var limitMaximumLength = validPicture && valueLength > 0 && valueLength > picture.Value.Scale;
                if (limitMaximumLength) {
                    valueLength = picture.Value.Scale;
                }
            }
            
            for (int i = 0; i < valueLength; i++) {
                var c = value[i];

                if (c < _charEscapeFlags.Length && !_charEscapeFlags[c]) {
                    continue;
                }

                string escapedValue = null;

                if (c < _charEscapeFlags.Length) {
                    escapedValue = $"{Grammar.ReleaseCharacter.Value}{c}"; 
                } else {
                    escapedValue = null;
                }

                if (escapedValue == null) {
                    continue;
                }

                if (i > lastWritePosition) {
                    int length = i - lastWritePosition;
                    int start = 0;

                    if (_writeBuffer == null || _writeBuffer.Length < length) {
                        char[] newBuffer = BufferUtils.RentBuffer(bufferPool, length);
                        
                        BufferUtils.ReturnBuffer(bufferPool, _writeBuffer);

                        _writeBuffer = newBuffer;
                    }

                    value.CopyTo(lastWritePosition, _writeBuffer, start, length - start);

                    // write unchanged chars before writing escaped text
                    _writer.Write(_writeBuffer, start, length - start);
                }

                lastWritePosition = i + 1;
                _writer.Write(escapedValue);
            }

            if (lastWritePosition == 0) {
                // no escaped text, write string of Maximum Length when Alphanumeric
                _writer.Write(value.Substring(0, valueLength));
            } else {
                int length = valueLength - lastWritePosition;

                if (_writeBuffer == null || _writeBuffer.Length < length) {
                    _writeBuffer = BufferUtils.EnsureBufferSize(bufferPool, length, _writeBuffer);
                }

                value.CopyTo(lastWritePosition, _writeBuffer, 0, length);

                // write remaining text
                _writer.Write(_writeBuffer, 0, length);
            }
        } else {
            WriteNull();
        }
    }
    
    public override void WriteValue(int value, Picture? picture = null) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

    public override void WriteValue(uint value, Picture? picture = null) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

    public override void WriteValue(long value, Picture? picture = null) {
        InternalWriteValue(EdiToken.Float);
        _writer.Write(value.ToEdiString(picture));
    }

    public override void WriteValue(ulong value, Picture? picture = null) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

    public override void WriteValue(float value, Picture? picture) {
        InternalWriteValue(EdiToken.Float);
        _writer.Write(value.ToEdiString(picture, Grammar.DecimalMark));
    }

    public override void WriteValue(float? value, Picture? picture = null) {
        if (value == null) {
            WriteNull();
        } else {
            InternalWriteValue(EdiToken.Float);
            _writer.Write(value.ToEdiString(picture, Grammar.DecimalMark));
        }
    }

    public override void WriteValue(double value, Picture? picture = null) {
        InternalWriteValue(EdiToken.Float);
        _writer.Write(value.ToEdiString(picture, Grammar.DecimalMark));
    }

    public override void WriteValue(double? value, Picture? picture = null) {
        if (value == null) {
            WriteNull();
        } else {
            InternalWriteValue(EdiToken.Float);
            _writer.Write(value.ToEdiString(picture, Grammar.DecimalMark));
        }
    }

    public override void WriteValue(bool value) {
        InternalWriteValue(EdiToken.Boolean);
        _writer.Write(value ? 1 : 0);
    }

    public override void WriteValue(short value, Picture? picture) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

   public override void WriteValue(ushort value, Picture? picture) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

    public override void WriteValue(char value) {
        InternalWriteValue(EdiToken.String);
        _writer.Write(value);
    }

    public override void WriteValue(sbyte value, Picture? picture) {
        InternalWriteValue(EdiToken.Integer);
        _writer.Write(((int?)value).ToEdiString(picture));
    }

    public override void WriteValue(decimal value, Picture? picture) {
        InternalWriteValue(EdiToken.Float);
        _writer.Write(value.ToEdiString(picture, Grammar.DecimalMark));
    }

    public override void WriteValue(DateTime value, string format) {
        InternalWriteValue(EdiToken.Date);
        _writer.Write(value.ToString(format ?? "yyyyMMddHHmmss", Culture));
    }

    public override void WriteValue(DateTimeOffset value, string format) {
        InternalWriteValue(EdiToken.Date);
        _writer.Write(value.UtcDateTime.ToString(format ?? "yyyyMMddHHmmss", Culture));
    }

    public override void WriteValue(Guid value) {
        InternalWriteValue(EdiToken.String);

        string text = null;

        text = value.ToString("D", CultureInfo.InvariantCulture);

        _writer.Write(text);
    }

    public override void WriteValue(TimeSpan value) {
        InternalWriteValue(EdiToken.String);
        string text = value.ToString(null, CultureInfo.InvariantCulture);
        _writer.Write(text);
    }

    public override void WriteValue(Uri value, Picture? picture = null) {
        if (value == null) {
            WriteNull();
        } else {
            InternalWriteValue(EdiToken.String);
            WriteEscapedString(value.OriginalString, picture);
        }
    }
    #endregion

    private void EnsureWriteBuffer() {
        if (_writeBuffer == null) {
            // maximum buffer sized used when writing iso date
            _writeBuffer = BufferUtils.RentBuffer(_arrayPool, 35);
        }
    }

    private void WriteIntegerValue(long value, Picture? picture) {
        if (value >= 0 && value <= 9) {
            _writer.Write((char)('0' + value));
        } else {
            ulong uvalue = (value < 0) ? (ulong)-value : (ulong)value;

            if (value < 0) {
                _writer.Write('-');
            }

            WriteIntegerValue(uvalue, picture);
        }
    }

    private void WriteIntegerValue(ulong uvalue, Picture? picture) {
        if (uvalue <= 9) {
            _writer.Write((char)('0' + uvalue));
        } else {
            EnsureWriteBuffer();

            int totalLength = MathUtils.IntLength(uvalue);
            int length = 0;

            do {
                _writeBuffer[totalLength - ++length] = (char)('0' + (uvalue % 10));
                uvalue /= 10;
            } while (uvalue != 0);

            _writer.Write(_writeBuffer, 0, length);
        }
    }
}
