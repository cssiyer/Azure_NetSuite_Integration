namespace PA.EDI.Model;

[Serializable]
public class EdiWriterException : EdiException
{
    public string Path { get; private set; }

    public EdiWriterException()
    {
    }

    public EdiWriterException(string message)
        : base(message)
    {
    }

    public EdiWriterException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    internal EdiWriterException(string message, Exception innerException, string path)
        : base(message, innerException)
    {
        Path = path;
    }

    internal static EdiWriterException Create(EdiWriter writer, string message, Exception ex) => Create(writer.ContainerPath, message, ex);

    internal static EdiWriterException Create(string path, string message, Exception ex)
    {
        message = EdiPosition.FormatMessage(null, path, message);

        return new EdiWriterException(message, ex, path);
    }
}