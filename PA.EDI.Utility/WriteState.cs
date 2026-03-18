namespace PA.EDI.Utility;

public enum WriteState
{
    Error = 0,

    Closed = 1,

    Segment = 2,

    Element = 3,

    Component = 4,
    
    Start = 5
}