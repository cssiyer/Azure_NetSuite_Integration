namespace PA.EDI.Model;

public interface IEdiGrammar
{
    char SegmentNameDelimiter { get; }

    char ComponentDataElementSeparator { get; }

    char DataElementSeparator { get; }

    char? DecimalMark { get; }

    char? ReleaseCharacter { get; }

    char[] Reserved { get; }

    char SegmentTerminator { get; }

    string ServiceStringAdviceTag { get; }

    string InterchangeHeaderTag { get; }

    string FunctionalGroupHeaderTag { get; }

    string MessageHeaderTag { get; }

    string MessageTrailerTag { get; }

    string FunctionalGroupTrailerTag { get; }

    string InterchangeTrailerTag { get; }

    bool IsSpecial(char character, EdiToken? tokenContext = null);

    void SetAdvice(char[] chars);

    void SetAdvice(char segmentNameDelimiter,
                   char dataElementSeparator,
                   char componentDataElementSeparator,
                   char segmentTerminator,
                   char? releaseCharacter,
                   char? reserved,
                   char? decimalMark);

}
