namespace PA.EDI.Model;

public enum EdiToken
{
    None = 0,

    SegmentStart = 1,

    SegmentName = 2,

    ElementStart = 3,

    ComponentStart = 4,

    String = 5,
    
    Integer = 6,

    Float = 7,
    
    Boolean = 8,

    Date = 9,

    Null = 10,
}
