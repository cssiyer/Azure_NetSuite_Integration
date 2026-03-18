namespace PA.EDI.Utility;

public delegate TResult MethodCall<T, TResult>(T target, params object[] args);