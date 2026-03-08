using System;

namespace EveOnline.Industry.Authentication;

public class TokenParsingException : Exception
{
    public TokenParsingException(string message) : base(message) { }
    public TokenParsingException(string message, Exception innerException) : base(message, innerException) { }
}
