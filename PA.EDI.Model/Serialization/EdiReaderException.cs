namespace PA.EDI.Model;

public class EdiReaderException : EdiException
{
    public int LineNumber { get; private set; }

    public int LinePosition { get; private set; }

    public string Path { get; private set; }

    public EdiReaderException()
    {
    }

    public EdiReaderException(string message)
        : base(message)
    {
    }

    public EdiReaderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    internal EdiReaderException(string message, Exception innerException, string path, int lineNumber, int linePosition)
        : base(message, innerException)
    {
        Path = path;
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    internal static EdiReaderException Create(EdiReader reader, string message) => Create(reader, message, null);

    internal static EdiReaderException Create(EdiReader reader, string message, Exception ex) => Create(reader as IEdiLineInfo, reader.Path, message, ex);

    internal static EdiReaderException Create(IEdiLineInfo lineInfo, string path, string message, Exception ex)
    {
        message = EdiPosition.FormatMessage(lineInfo, path, message);

        int lineNumber;
        int linePosition;
        if (lineInfo != null && lineInfo.HasLineInfo()) {
            lineNumber = lineInfo.LineNumber;
            linePosition = lineInfo.LinePosition;
        } else {
            lineNumber = 0;
            linePosition = 0;
        }

        return new EdiReaderException(message, ex, path, lineNumber, linePosition);
    }
}