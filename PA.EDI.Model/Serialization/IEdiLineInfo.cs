namespace PA.EDI.Model;

public interface IEdiLineInfo
{
    bool HasLineInfo();

    int LineNumber { get; }

    int LinePosition { get; }
}