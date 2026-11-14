namespace StaticNorth.AsyncApi.Core;

/// <summary>The direction of an operation from the documented application's perspective.</summary>
public enum AsyncApiOperationAction
{
    /// <summary>The application sends messages.</summary>
    Send,

    /// <summary>The application receives messages.</summary>
    Receive
}
