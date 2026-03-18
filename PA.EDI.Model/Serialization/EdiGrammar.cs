namespace PA.EDI.Model;

/// <summary>
/// Essentialy these are the rules for X12, EDIFact or TRADACOMS.
/// </summary>
public class EdiGrammar : IEdiGrammar
{
    char[] _separators;

    bool _canImplicitlyEscapeSegmentNameDelimiter = false;

    public EdiGrammar() {
        ComponentDataElementSeparator = ':';
        SegmentNameDelimiter = DataElementSeparator = '+';
        DecimalMark = '.';
        ReleaseCharacter = '?';
        Reserved = [' '];
        SegmentTerminator = '\'';
        
        ServiceStringAdviceTag = "UNA";
        InterchangeHeaderTag = "UNB";
        FunctionalGroupHeaderTag = "UNG";
        MessageHeaderTag = "UNH";
        MessageTrailerTag = "UNT";
        FunctionalGroupTrailerTag = "UNE";
        InterchangeTrailerTag = "UNZ";
    }

    public EdiGrammar(IEdiGrammar grammar) {
        ComponentDataElementSeparator = grammar.ComponentDataElementSeparator;
        DataElementSeparator = grammar.DataElementSeparator;
        DecimalMark = grammar.DecimalMark;
        ReleaseCharacter = grammar.ReleaseCharacter;
        Reserved = grammar.Reserved.Clone() as char[];
        SegmentTerminator = grammar.SegmentTerminator;

        ServiceStringAdviceTag = grammar.ServiceStringAdviceTag;
        InterchangeHeaderTag = grammar.InterchangeHeaderTag;
        FunctionalGroupHeaderTag = grammar.FunctionalGroupHeaderTag;
        MessageHeaderTag = grammar.MessageHeaderTag;
        MessageTrailerTag = grammar.MessageTrailerTag;
        FunctionalGroupTrailerTag = grammar.FunctionalGroupTrailerTag;
        InterchangeTrailerTag = grammar.InterchangeTrailerTag;
    }


    private char[] Separators {
        get {
            if (_separators == null) {
                _separators = new[] {
                    SegmentNameDelimiter,
                    ComponentDataElementSeparator,
                    DataElementSeparator,
                    SegmentTerminator
                }.Distinct().ToArray();
                _canImplicitlyEscapeSegmentNameDelimiter = _separators.Length == 4; 
            }
            return _separators;
        }
    }

    public char SegmentNameDelimiter { get; protected set; }

    public char ComponentDataElementSeparator { get; protected set; }

    public char DataElementSeparator { get; protected set; }

    public char? DecimalMark { get; protected set; }

    public char? ReleaseCharacter { get; protected set; }

    public char[] Reserved { get; protected set; }

    public char SegmentTerminator { get; protected set; }

    public string ServiceStringAdviceTag { get; protected set; }

    public string InterchangeHeaderTag { get; protected set; }

    public string FunctionalGroupHeaderTag { get; protected set; }

    public string MessageHeaderTag { get; protected set; }

    public string MessageTrailerTag { get; protected set; }

    public string FunctionalGroupTrailerTag { get; protected set; }

    public string InterchangeTrailerTag { get; protected set; }

    public bool IsSpecial(char character, EdiToken? tokenContext = null) => 
        Separators.Contains(character) && 
        !(tokenContext == EdiToken.ComponentStart && _canImplicitlyEscapeSegmentNameDelimiter && SegmentNameDelimiter.Equals(character));

    public void SetAdvice(char[] chars) {
        ComponentDataElementSeparator = chars[0];
        SegmentNameDelimiter = DataElementSeparator = chars[1];
        DecimalMark = chars[2];
        ReleaseCharacter = chars[3];
        Reserved = [chars[4]];
        SegmentTerminator = chars[5];
        _separators = null;
    }

    public void SetAdvice(char segmentNameDelimiter,
                          char dataElementSeparator,
                          char componentDataElementSeparator,
                          char segmentTerminator,
                          char? releaseCharacter,
                          char? reserved,
                          char? decimalMark) {
        ComponentDataElementSeparator = componentDataElementSeparator;
        DataElementSeparator = dataElementSeparator;
        SegmentNameDelimiter = segmentNameDelimiter;
        ReleaseCharacter = releaseCharacter;
        Reserved = reserved.HasValue ? [reserved.Value] : [];
        DecimalMark = decimalMark;
        SegmentTerminator = segmentTerminator;
        _separators = null;
    }

    public static IEdiGrammar NewEdiFact() => new EdiGrammar();

    public static IEdiGrammar NewTradacoms() => new EdiGrammar() {
        SegmentNameDelimiter = '=',
        ComponentDataElementSeparator = ':',
        DataElementSeparator = '+',
        DecimalMark = null,
        ReleaseCharacter = '?',
        Reserved = [' '],
        SegmentTerminator = '\'',
        ServiceStringAdviceTag = null,
        InterchangeHeaderTag = "STX",
        FunctionalGroupHeaderTag = "BAT",
        MessageHeaderTag = "MHD",
        MessageTrailerTag = "MTR",
        FunctionalGroupTrailerTag = "EOB",
        InterchangeTrailerTag = "END",
    };

    public static IEdiGrammar NewX12() => new EdiGrammar() {
        SegmentNameDelimiter = '*',
        ComponentDataElementSeparator = '>',
        DataElementSeparator = '*',
        DecimalMark = '.',
        ReleaseCharacter = null,
        Reserved = [],
        SegmentTerminator = '~',
        ServiceStringAdviceTag = null,
        InterchangeHeaderTag = "ISA",
        FunctionalGroupHeaderTag = "GS",
        MessageHeaderTag = "ST",
        MessageTrailerTag = "SE",
        FunctionalGroupTrailerTag = "GE",
        InterchangeTrailerTag = "IEA",
    };

    public EdiGrammar Clone() => new EdiGrammar(this);
}
