namespace PA.EDI.Model;

[Serializable]
public class EdiException : Exception
{
    public EdiException()
    {
    }

    public EdiException(string message)
        : base(message)
    {
    }

    public EdiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    internal static EdiException Create(IEdiLineInfo lineInfo, string path, string message) {
        message = EdiPosition.FormatMessage(lineInfo, path, message);

        return new EdiException(message);
    }
}