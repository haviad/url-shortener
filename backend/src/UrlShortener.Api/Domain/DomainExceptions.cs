namespace UrlShortener.Api.Domain;

/// <summary>The request breaks a rule of the domain. Maps to HTTP 400.</summary>
public class DomainException(string message) : Exception(message);

/// <summary>Another link has this alias. Maps to HTTP 409.</summary>
public sealed class CodeTakenException(string code)
    : DomainException($"The alias \"{code}\" is already in use.");

/// <summary>The link is turned off. Maps to HTTP 410.</summary>
public sealed class LinkOffException() : DomainException("This link is turned off.");
