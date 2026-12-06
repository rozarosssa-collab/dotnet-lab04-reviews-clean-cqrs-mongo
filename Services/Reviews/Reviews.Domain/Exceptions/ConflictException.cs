namespace Reviews.Domain.Exceptions;

/// <summary>Конфлікт стану, зокрема конфлікт версій при одночасній зміні документа.</summary>
public class ConflictException(string message) : Exception(message);
